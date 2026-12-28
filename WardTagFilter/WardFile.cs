using System;
using System.IO;

namespace WardTagFilter;

/// <summary>Keeps the ward data on disk between sessions, in the plugin's own config folder.</summary>
public sealed class WardFile(WardStore store)
{
    private readonly string path = Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), "wards.json");
    private int savedRevision;

    public void Load()
    {
        try
        {
            if (File.Exists(path))
                store.AddFromJson(File.ReadAllText(path));
        }
        catch (Exception ex)
        {
            Plugin.Log.Error(ex, "Could not read the saved wards; starting empty");
        }

        savedRevision = store.Revision;
    }

    public void SaveIfChanged()
    {
        if (savedRevision == store.Revision)
            return;

        try
        {
            // Write to the side first, so that a crash cannot leave half a file.
            File.WriteAllText(path + ".tmp", store.ToJson());
            File.Move(path + ".tmp", path, true);
            savedRevision = store.Revision;
        }
        catch (Exception ex)
        {
            Plugin.Log.Error(ex, "Could not save the wards");
        }
    }
}
