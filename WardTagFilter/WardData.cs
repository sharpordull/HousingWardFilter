using System;
using System.Collections.Generic;
using System.Linq;

namespace WardTagFilter;

public readonly record struct DistrictKey(ushort WorldId, ushort TerritoryId);

/// <summary>One owned plot. Ward and plot numbers are 1-based, as shown in game.</summary>
public sealed record Plot(int Ward, int Number, string Owner, bool OpenToVisitors, byte[] Tags)
{
    public bool IsSubdivision => Number > 30;
}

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

/// <summary>Everything seen this session. Only used from the game's main thread.</summary>
public sealed class WardStore
{
    private readonly Dictionary<DistrictKey, SortedDictionary<int, IReadOnlyList<Plot>>> districts = [];

    /// <summary>Increases on every change, so that views know when to refresh.</summary>
    public int Revision { get; private set; }

    /// <summary>The district of the ward that was viewed last.</summary>
    public DistrictKey? Latest { get; private set; }

    public IEnumerable<DistrictKey> Districts => districts.Keys;

    public void SetWard(DistrictKey district, int ward, IReadOnlyList<Plot> plots)
    {
        if (!districts.TryGetValue(district, out var wards))
            districts[district] = wards = [];

        wards[ward] = plots;
        Latest = district;
        Revision++;
    }

    public int WardsSeen(DistrictKey district) =>
        districts.TryGetValue(district, out var wards) ? wards.Count : 0;

    public IEnumerable<int> MissingWards(DistrictKey district, int wardCount) =>
        Enumerable.Range(1, wardCount)
                  .Where(w => !districts.TryGetValue(district, out var wards) || !wards.ContainsKey(w));

    public IEnumerable<Plot> Plots(DistrictKey district) =>
        districts.TryGetValue(district, out var wards) ? wards.Values.SelectMany(p => p) : [];

    public void Clear()
    {
        districts.Clear();
        Latest = null;
        Revision++;
    }
}
