using System;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using WardTagFilter.Windows;

namespace WardTagFilter;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/wardtags";

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager Commands { get; private set; } = null!;
    [PluginService] internal static IDataManager Data { get; private set; } = null!;
    [PluginService] internal static IGameInteropProvider Interop { get; private set; } = null!;
    [PluginService] internal static IAddonLifecycle AddonLifecycle { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private readonly Configuration config;
    private readonly WindowSystem windows = new("WardTagFilter");
    private readonly MainWindow mainWindow;
    private readonly WardListener listener;
    private readonly WardLoader loader = new(WardMenu.IsReady, WardMenu.SelectWard);
    private readonly PlotTravel travel = new(new Lifestream(PluginInterface), IsPlayerFree, WardMenu.CancelOne);
    private readonly WardFile file;

    // The ward menu closed during a trip, so the window stays for its Stop button and closes afterwards.
    private bool closeAfterTrip;

    public Plugin()
    {
        config = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        var store = new WardStore();

        // First, because it throws if a game patch moved the function. Nothing needs undoing at this point.
        listener = new WardListener(store, loader);

        file = new WardFile(store);
        file.Load();

        mainWindow = new MainWindow(config, store, loader, travel);
        windows.AddWindow(mainWindow);

        Commands.AddHandler(CommandName, new CommandInfo((_, _) => mainWindow.Toggle())
        {
            HelpMessage = "Show or hide the ward tag filter.",
        });

        PluginInterface.UiBuilder.Draw += windows.Draw;
        PluginInterface.UiBuilder.OpenMainUi += mainWindow.Toggle;
        Framework.Update += OnUpdate;
        AddonLifecycle.RegisterListener(AddonEvent.PostSetup, WardMenu.Name, OnWardMenuOpened);
        AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, WardMenu.Name, OnWardMenuClosed);
    }

    public void Dispose()
    {
        Framework.Update -= OnUpdate;
        loader.Stop();
        AddonLifecycle.UnregisterListener(AddonEvent.PostSetup, WardMenu.Name, OnWardMenuOpened);
        AddonLifecycle.UnregisterListener(AddonEvent.PreFinalize, WardMenu.Name, OnWardMenuClosed);
        PluginInterface.UiBuilder.OpenMainUi -= mainWindow.Toggle;
        PluginInterface.UiBuilder.Draw -= windows.Draw;
        Commands.RemoveHandler(CommandName);
        windows.RemoveAllWindows();
        listener.Dispose();
        file.SaveIfChanged();
    }

    private void OnUpdate(IFramework framework)
    {
        try
        {
            loader.Tick(DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Could not load the next ward");
            loader.Stop("Stopped because of an error. See /xllog.");
        }

        travel.Tick(DateTime.UtcNow);
        if (!closeAfterTrip || travel.IsActive)
            return;

        closeAfterTrip = false;
        if (travel.Message == null)
            mainWindow.IsOpen = false;
    }

    private static bool IsPlayerFree() => !Condition.Any(
        ConditionFlag.Occupied, ConditionFlag.OccupiedInEvent, ConditionFlag.OccupiedInQuestEvent,
        ConditionFlag.OccupiedInCutSceneEvent, ConditionFlag.OccupiedSummoningBell,
        ConditionFlag.BetweenAreas, ConditionFlag.BetweenAreas51);

    private void OnWardMenuOpened(AddonEvent type, AddonArgs args)
    {
        closeAfterTrip = false;
        if (config.OpenWithWardMenu)
            mainWindow.IsOpen = true;
    }

    private void OnWardMenuClosed(AddonEvent type, AddonArgs args)
    {
        loader.OnMenuClosed();
        file.SaveIfChanged();
        if (!config.OpenWithWardMenu)
            return;

        if (travel.IsActive)
            closeAfterTrip = true;
        else
            mainWindow.IsOpen = false;
    }
}
