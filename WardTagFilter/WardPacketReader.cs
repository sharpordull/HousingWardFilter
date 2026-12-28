using System;
using System.Collections.Generic;
using System.Text;
using FFXIVClientStructs.FFXIV.Client.Game.Network;

namespace WardTagFilter;

public static unsafe class WardPacketReader
{
    /// <summary>Copies what we need out of the game's memory; the packet is not valid after the hook returns.</summary>
    public static (DistrictKey District, int Ward, List<Plot> Plots) Read(HousingPortalPacket* packet)
    {
        var district = new DistrictKey(packet->HouseId.WorldId, packet->HouseId.TerritoryTypeId);
        var ward = packet->HouseId.WardIndex + 1;
        var plots = new List<Plot>(60);

        var entries = packet->HouseInfoEntries;
        for (var i = 0; i < entries.Length; i++)
        {
            ref var entry = ref entries[i];

            // The remaining fields are leftovers from other data when nobody owns the plot.
            if (!entry.InfoFlags.HasFlag(HousingPortalPacket.HouseInfoFlags.PlotOwned))
                continue;

            var tags = new List<byte>(3);
            foreach (var tag in entry.HouseAppeals)
            {
                if (tag != 0 && !tags.Contains(tag))
                    tags.Add(tag);
            }

            plots.Add(new Plot(
                ward,
                i + 1,
                ReadName(entry.OwnerName),
                entry.InfoFlags.HasFlag(HousingPortalPacket.HouseInfoFlags.VisitorsAllowed),
                tags.ToArray()));
        }

        return (district, ward, plots);
    }

    // Names can fill all 32 bytes without a terminator.
    private static string ReadName(ReadOnlySpan<byte> bytes)
    {
        var end = bytes.IndexOf((byte)0);
        return Encoding.UTF8.GetString(end < 0 ? bytes : bytes[..end]);
    }
}
