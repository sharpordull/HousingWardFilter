using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Lumina.Excel.Sheets;

namespace WardTagFilter.Windows;

public sealed class MainWindow : Window
{
    private const string PlotMenu = "plotmenu";

    private readonly Configuration config;
    private readonly WardStore store;
    private readonly WardLoader loader;
    private readonly PlotTravel travel;

    // Names come from the game's own data, so they follow the client language.
    private readonly List<(byte Id, string Name)> tags;
    private readonly Dictionary<byte, string> tagNames;

    private readonly ThemePainter painter = new();

    private DistrictKey? selected;
    private DistrictKey? lastLatest;
    private List<SeenPlot> results = [];
    private int resultsRevision = -1;
    private bool dirty = true;

    // The plot whose right-click menu is open.
    private (DistrictKey District, Plot Plot)? menuTarget;

    public MainWindow(Configuration config, WardStore store, WardLoader loader, PlotTravel travel)
        : base("Ward Tag Filter###WardTagFilter")
    {
        this.config = config;
        this.store = store;
        this.loader = loader;
        this.travel = travel;

        tags = Plugin.Data.GetExcelSheet<HousingAppeal>()
                     .Where(r => r.RowId is > 0 and <= byte.MaxValue)
                     .OrderBy(r => r.Order)
                     .Select(r => ((byte)r.RowId, r.Tag.ExtractText()))
                     .Where(t => t.Item2.Length > 0)
                     .ToList();
        tagNames = tags.ToDictionary(t => t.Id, t => t.Name);

        Size = new Vector2(540, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(380, 260),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public override void PreDraw()
    {
        painter.Push(Themes.Find(config.Theme));

        Position = null;
        if (!config.AttachToWardMenu)
            return;

        var menu = Plugin.GameGui.GetAddonByName(WardMenu.Name);
        if (menu.IsNull || !menu.IsVisible)
            return;

        Position = ImGuiHelpers.MainViewport.Pos + menu.Position + new Vector2(menu.ScaledWidth, 0);
        PositionCondition = ImGuiCond.Always;
    }

    public override void PostDraw() => painter.Pop();

    public override void Draw()
    {
        painter.DrawBackground(config.AnimateGlitter);
        // Follow the game to whichever district was viewed last.
        if (store.Latest != lastLatest)
        {
            selected = lastLatest = store.Latest;
            dirty = true;
        }

        if (selected == null && (selected = store.MostRecent()) != null)
            dirty = true;

        DrawFilters();
        ImGui.Separator();

        if (selected is not { } district)
        {
            ImGui.TextWrapped("Open a residential ward menu at an aetheryte (Residential District Aethernet, " +
                              "then Go to specified ward) and click a ward to load its plots.");
            return;
        }

        DrawDistrict(district);
        DrawLoader(district);
        DrawTrip();
        RefreshResults(district);
        if (DrawResults(district))
            ImGui.OpenPopup(PlotMenu);
        DrawPlotMenu();
    }

    private void DrawFilters()
    {
        var preview = config.SelectedTags.Count == 0
            ? "Any tag"
            : string.Join(", ", tags.Where(t => config.SelectedTags.Contains(t.Id)).Select(t => t.Name));

        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X - (60 * ImGuiHelpers.GlobalScale));
        using (var combo = ImRaii.Combo("##tags", preview, ImGuiComboFlags.HeightLarge))
        {
            if (combo)
            {
                foreach (var (id, name) in tags)
                {
                    var on = config.SelectedTags.Contains(id);
                    if (!ImGui.Selectable($"{name}##{id}", on, ImGuiSelectableFlags.DontClosePopups))
                        continue;

                    if (!config.SelectedTags.Remove(id))
                        config.SelectedTags.Add(id);
                    Changed();
                }
            }
        }

        ImGui.SameLine();
        if (ImGui.Button("Reset"))
        {
            config.SelectedTags.Clear();
            Changed();
        }

        var onlyOpen = config.OnlyOpenToVisitors;
        if (ImGui.Checkbox("Open to visitors", ref onlyOpen))
        {
            config.OnlyOpenToVisitors = onlyOpen;
            Changed();
        }

        ImGui.SameLine();
        var matchAll = config.MatchAllTags;
        if (ImGui.Checkbox("Match every tag", ref matchAll))
        {
            config.MatchAllTags = matchAll;
            Changed();
        }

        ImGui.SameLine();
        if (ImGui.Button("Options"))
            ImGui.OpenPopup("options");

        using var popup = ImRaii.Popup("options");
        if (!popup)
            return;

        DrawThemePicker();
        ImGui.Separator();

        var openWithMenu = config.OpenWithWardMenu;
        if (ImGui.Checkbox("Open and close with the ward menu", ref openWithMenu))
        {
            config.OpenWithWardMenu = openWithMenu;
            config.Save();
        }

        var attach = config.AttachToWardMenu;
        if (ImGui.Checkbox("Attach to the ward menu", ref attach))
        {
            config.AttachToWardMenu = attach;
            config.Save();
        }

        var maxAge = config.MaxAgeHours;
        ImGui.SetNextItemWidth(120 * ImGuiHelpers.GlobalScale);
        if (ImGui.InputInt("Hours until a ward is out of date", ref maxAge))
        {
            config.MaxAgeHours = Math.Clamp(maxAge, 1, 24 * 365);
            config.Save();
        }

        using (ImRaii.Disabled(!ImGui.GetIO().KeyCtrl || loader.IsRunning))
        {
            if (ImGui.Button("Forget all saved wards"))
                store.Clear();
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("Hold Ctrl to use this.");
    }

    private void DrawThemePicker()
    {
        const string dalamudName = "Same as Dalamud";
        var theme = Themes.Find(config.Theme);

        ImGui.SetNextItemWidth(180 * ImGuiHelpers.GlobalScale);
        using (var combo = ImRaii.Combo("Theme", theme?.Name ?? dalamudName, ImGuiComboFlags.HeightLargest))
        {
            if (combo)
            {
                Option(Themes.DalamudId, dalamudName, theme == null);
                foreach (var option in Themes.All)
                    Option(option.Id, option.Name, option == theme);
            }
        }

        if (theme is not { Glitter: true })
            return;

        var animate = config.AnimateGlitter;
        if (ImGui.Checkbox("Animate the glitter", ref animate))
        {
            config.AnimateGlitter = animate;
            config.Save();
        }

        void Option(string id, string name, bool isSelected)
        {
            // Stay open, so that themes can be tried one after another.
            if (!ImGui.Selectable($"{name}##{id}", isSelected, ImGuiSelectableFlags.DontClosePopups))
                return;

            config.Theme = id;
            config.Save();
        }
    }

    private void DrawDistrict(DistrictKey district)
    {
        ImGui.SetNextItemWidth(-1);
        using (var combo = ImRaii.Combo("##district", DistrictName(district)))
        {
            if (combo)
            {
                foreach (var option in store.Districts)
                {
                    if (ImGui.Selectable(DistrictName(option), option == district))
                    {
                        selected = option;
                        dirty = true;
                    }
                }
            }
        }

        var seen = store.WardsSeen(district);
        ImGui.TextDisabled($"{seen} of {WardStore.WardCount} wards loaded");
        ImGui.SameLine();
        ImGui.TextDisabled($"- {results.Count} matching plots");
    }

    private void DrawLoader(DistrictKey district)
    {
        if (loader.IsRunning)
        {
            if (ImGui.Button("Stop"))
                loader.Stop();

            ImGui.SameLine();
            ImGui.ProgressBar((float)loader.Done / loader.Total, new Vector2(-1, 0), $"{loader.Done} of {loader.Total}");
            return;
        }

        var now = DateTime.UtcNow;
        var wards = store.WardsToLoad(district, now.AddHours(-config.MaxAgeHours)).ToList();
        var isMenuDistrict = loader.MenuDistrict == district;

        using (ImRaii.Disabled(!isMenuDistrict || travel.IsActive))
        {
            var label = wards.Count > 0
                ? $"Load {wards.Count} missing or old wards###load"
                : $"Reload all {WardStore.WardCount} wards###load";
            if (ImGui.Button(label))
                loader.Start(wards.Count > 0 ? wards : Enumerable.Range(1, WardStore.WardCount), now);
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            ImGui.SetTooltip(!isMenuDistrict
                ? "Open this district's ward menu first."
                : "Selects each ward in the game menu for you, about one per second.\n" +
                  "This sends the same requests to the server as clicking them." +
                  (wards.Count > 0 ? $"\n\nWards: {string.Join(", ", wards)}" : string.Empty));
        }

        if (loader.Message != null)
            ImGui.TextWrapped(loader.Message);
    }

    private void DrawTrip()
    {
        if (travel.IsActive)
        {
            if (ImGui.Button("Stop###stoptrip"))
                travel.Stop();

            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted($"Going to {travel.Destination}");
        }
        else if (travel.Message != null)
        {
            ImGui.TextWrapped(travel.Message);
        }
    }

    private void DrawPlotMenu()
    {
        using var popup = ImRaii.Popup(PlotMenu);
        if (!popup || menuTarget is not { } target)
            return;

        // Includes the world, because going there may mean changing it.
        ImGui.TextDisabled($"{DistrictName(target.District)}, ward {target.Plot.Ward}, plot {target.Plot.Number}");

        var problem = travel.Problem(target.District);
        using (ImRaii.Disabled(problem != null))
        {
            if (ImGui.Selectable("Go to plot"))
            {
                loader.Stop();
                travel.Start(target.District, target.Plot, DateTime.UtcNow);
            }
        }

        if (problem != null)
            ImGui.TextDisabled(problem);
    }

    private void RefreshResults(DistrictKey district)
    {
        if (selected != district)
            return; // Changed in the dropdown just now; refresh on the next frame.
        if (!dirty && resultsRevision == store.Revision)
            return;

        results = store.Plots(district)
                       .Where(p => PlotFilter.Matches(p.Plot, config.SelectedTags, config.MatchAllTags, config.OnlyOpenToVisitors))
                       .ToList();
        resultsRevision = store.Revision;
        dirty = false;
    }

    /// <summary>Returns whether a row was right-clicked.</summary>
    private bool DrawResults(DistrictKey district)
    {
        using var table = ImRaii.Table("plots", 6,
            ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable,
            ImGui.GetContentRegionAvail());
        if (!table)
            return false;

        var clicked = false;

        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Ward", ImGuiTableColumnFlags.WidthFixed, 40 * ImGuiHelpers.GlobalScale);
        ImGui.TableSetupColumn("Plot", ImGuiTableColumnFlags.WidthFixed, 60 * ImGuiHelpers.GlobalScale);
        ImGui.TableSetupColumn("Open", ImGuiTableColumnFlags.WidthFixed, 40 * ImGuiHelpers.GlobalScale);
        ImGui.TableSetupColumn("Tags", ImGuiTableColumnFlags.WidthStretch, 2);
        ImGui.TableSetupColumn("Owner", ImGuiTableColumnFlags.WidthStretch, 1);
        ImGui.TableSetupColumn("Updated", ImGuiTableColumnFlags.WidthFixed, 60 * ImGuiHelpers.GlobalScale);
        ImGui.TableHeadersRow();

        // Up to 1,800 rows, so only build the visible ones.
        var clipper = new ImGuiListClipper();
        clipper.Begin(results.Count);
        while (clipper.Step())
        {
            for (var i = clipper.DisplayStart; i < clipper.DisplayEnd; i++)
                clicked |= DrawRow(district, results[i]);
        }

        clipper.End();
        return clicked;
    }

    private bool DrawRow(DistrictKey district, SeenPlot row)
    {
        var plot = row.Plot;
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        ImGui.Selectable($"{plot.Ward}##{plot.Ward}-{plot.Number}", false, ImGuiSelectableFlags.SpanAllColumns);
        var clicked = ImGui.IsItemClicked(ImGuiMouseButton.Right);
        if (clicked)
            menuTarget = (district, plot);
        ImGui.TableNextColumn();
        ImGui.TextUnformatted(plot.IsSubdivision ? $"{plot.Number} (sub)" : plot.Number.ToString());
        ImGui.TableNextColumn();
        ImGui.TextUnformatted(plot.OpenToVisitors ? "Yes" : "No");
        ImGui.TableNextColumn();
        ImGui.TextUnformatted(string.Join(", ", plot.Tags.Select(t => tagNames.GetValueOrDefault(t, $"Tag {t}"))));
        ImGui.TableNextColumn();
        ImGui.TextUnformatted(plot.Owner);
        ImGui.TableNextColumn();
        ImGui.TextDisabled(Age(DateTime.UtcNow - row.SeenUtc));
        return clicked;
    }

    private static string Age(TimeSpan age) => age switch
    {
        { TotalMinutes: < 1 } => "now",
        { TotalHours: < 1 } => $"{(int)age.TotalMinutes}m ago",
        { TotalDays: < 1 } => $"{(int)age.TotalHours}h ago",
        _ => $"{(int)age.TotalDays}d ago",
    };

    private void Changed()
    {
        config.Save();
        dirty = true;
    }

    private static string DistrictName(DistrictKey key)
    {
        var place = Plugin.Data.GetExcelSheet<TerritoryType>().GetRowOrDefault(key.TerritoryId)
                          ?.PlaceName.ValueNullable?.Name.ExtractText();
        var world = Plugin.Data.GetExcelSheet<World>().GetRowOrDefault(key.WorldId)?.Name.ExtractText();
        return $"{place ?? $"District {key.TerritoryId}"} ({world ?? $"World {key.WorldId}"})";
    }
}
