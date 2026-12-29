using System.Linq;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;

// Lifestream's own address book entry. The order and types have to match its AddressBookEntryTuple exactly.
using Address = (string Name, int World, int City, int Ward, int PropertyType, int Plot, int Apartment,
    bool ApartmentSubdivision, bool AliasEnabled, string Alias);

namespace WardTagFilter;

/// <summary>Travels to a plot. Any call can throw if the other plugin is missing or gets unloaded.</summary>
public interface ITravelPlugin
{
    bool IsLoaded { get; }

    bool IsBusy();

    void GoTo(DistrictKey district, Plot plot);

    void Abort();
}

/// <summary>Calls the Lifestream plugin, which does all of the travelling.</summary>
public sealed class Lifestream(IDalamudPluginInterface pluginInterface) : ITravelPlugin
{
    private const int House = 0;

    private readonly ICallGateSubscriber<bool> isBusy = pluginInterface.GetIpcSubscriber<bool>("Lifestream.IsBusy");
    private readonly ICallGateSubscriber<object> abort = pluginInterface.GetIpcSubscriber<object>("Lifestream.Abort");
    private readonly ICallGateSubscriber<Address, object> goTo =
        pluginInterface.GetIpcSubscriber<Address, object>("Lifestream.GoToHousingAddress");

    public bool IsLoaded => pluginInterface.InstalledPlugins.Any(p => p is { InternalName: "Lifestream", IsLoaded: true });

    public bool IsBusy() => isBusy.InvokeFunc();

    public void Abort() => abort.InvokeAction();

    public void GoTo(DistrictKey district, Plot plot)
    {
        if (City(district.TerritoryId) is { } city)
            goTo.InvokeAction((string.Empty, district.WorldId, city, plot.Ward, House, plot.Number, 1, false, false, string.Empty));
    }

    /// <summary>The aetheryte of the city a district belongs to, which is how Lifestream names districts.</summary>
    public static int? City(ushort territoryId) => territoryId switch
    {
        339 => 8,   // Mist, Limsa Lominsa
        340 => 2,   // The Lavender Beds, Gridania
        341 => 9,   // The Goblet, Ul'dah
        641 => 111, // Shirogane, Kugane
        979 => 70,  // Empyreum, Foundation
        _ => null,
    };
}
