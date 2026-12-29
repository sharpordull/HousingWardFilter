using System;
using System.Collections.Generic;
using Dalamud.Configuration;

namespace WardTagFilter;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>Open and close the window together with the game's ward menu.</summary>
    public bool OpenWithWardMenu { get; set; } = true;

    /// <summary>Keep the window attached to the right-hand side of the ward menu.</summary>
    public bool AttachToWardMenu { get; set; } = true;

    public bool OnlyOpenToVisitors { get; set; }

    public bool MatchAllTags { get; set; }

    /// <summary>Loaded wards older than this count as out of date.</summary>
    public int MaxAgeHours { get; set; } = 24;

    /// <summary>See <see cref="Themes"/>.</summary>
    public string Theme { get; set; } = Themes.DalamudId;

    /// <summary>Turn off for a still version of the Glitter theme.</summary>
    public bool AnimateGlitter { get; set; } = true;

    /// <summary>HousingAppeal row IDs.</summary>
    public HashSet<byte> SelectedTags { get; set; } = [];

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
