using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WardTagFilter;

public readonly record struct DistrictKey(ushort WorldId, ushort TerritoryId);

/// <summary>One owned plot. Ward and plot numbers are 1-based, as shown in game.</summary>
public sealed record Plot(int Ward, int Number, string Owner, bool OpenToVisitors, byte[] Tags)
{
    [JsonIgnore]
    public bool IsSubdivision => Number > 30;
}

/// <summary>A plot and when its ward was last received from the game.</summary>
public readonly record struct SeenPlot(Plot Plot, DateTime SeenUtc);

public static class PlotFilter
{
    public static bool Matches(Plot plot, IReadOnlySet<byte> tags, bool matchAll, bool onlyOpen)
    {
        if (onlyOpen && !plot.OpenToVisitors)
            return false;
        if (tags.Count == 0)
            return true;
        return matchAll ? tags.All(t => plot.Tags.Contains(t)) : plot.Tags.Any(tags.Contains);
    }
}

/// <summary>All known wards, including those saved in earlier sessions. Only used from the game's main thread.</summary>
public sealed class WardStore
{
    public const int WardCount = 30;

    private sealed record SavedWard(ushort World, ushort Territory, int Ward, DateTime SeenUtc, IReadOnlyList<Plot> Plots);

    private readonly Dictionary<DistrictKey, SortedDictionary<int, (DateTime SeenUtc, IReadOnlyList<Plot> Plots)>> districts = [];

    /// <summary>Increases on every change, so that views know when to refresh.</summary>
    public int Revision { get; private set; }

    /// <summary>The district of the ward that was received last in this session.</summary>
    public DistrictKey? Latest { get; private set; }

    public IEnumerable<DistrictKey> Districts => districts.Keys;

    public void SetWard(DistrictKey district, int ward, IReadOnlyList<Plot> plots, DateTime seenUtc)
    {
        Put(district, ward, plots, seenUtc);
        Latest = district;
    }

    public int WardsSeen(DistrictKey district) =>
        districts.TryGetValue(district, out var wards) ? wards.Count : 0;

    /// <summary>Wards that were never loaded, or were loaded before the given time.</summary>
    public IEnumerable<int> WardsToLoad(DistrictKey district, DateTime olderThanUtc)
    {
        var wards = districts.GetValueOrDefault(district);
        return Enumerable.Range(1, WardCount)
                         .Where(w => wards == null || !wards.TryGetValue(w, out var seen) || seen.SeenUtc < olderThanUtc);
    }

    public IEnumerable<SeenPlot> Plots(DistrictKey district) =>
        districts.TryGetValue(district, out var wards)
            ? wards.Values.SelectMany(w => w.Plots.Select(p => new SeenPlot(p, w.SeenUtc)))
            : [];

    /// <summary>The district with the newest data, for when no ward menu has been opened yet.</summary>
    public DistrictKey? MostRecent() =>
        districts.Count == 0 ? null : districts.MaxBy(d => d.Value.Values.Max(w => w.SeenUtc)).Key;

    public void Clear()
    {
        districts.Clear();
        Latest = null;
        Revision++;
    }

    public string ToJson() => JsonSerializer.Serialize(
        districts.SelectMany(d => d.Value.Select(w =>
            new SavedWard(d.Key.WorldId, d.Key.TerritoryId, w.Key, w.Value.SeenUtc, w.Value.Plots))));

    /// <summary>Adds saved wards. Throws if the text is not valid, without changing anything.</summary>
    public void AddFromJson(string json)
    {
        var saved = JsonSerializer.Deserialize<List<SavedWard>>(json) ?? [];
        if (saved.Any(w => w is null || w.Ward is < 1 or > WardCount || w.Plots is null ||
                           w.Plots.Any(p => p is null || p.Owner is null || p.Tags is null)))
            throw new JsonException("The saved ward data is incomplete.");

        foreach (var w in saved)
            Put(new DistrictKey(w.World, w.Territory), w.Ward, w.Plots, w.SeenUtc);
    }

    private void Put(DistrictKey district, int ward, IReadOnlyList<Plot> plots, DateTime seenUtc)
    {
        if (!districts.TryGetValue(district, out var wards))
            districts[district] = wards = [];

        wards[ward] = (seenUtc, plots);
        Revision++;
    }
}
