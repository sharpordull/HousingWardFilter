using System;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Game.Network;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace WardTagFilter;

/// <summary>Records each ward's plot list as the game receives it.</summary>
public sealed unsafe class WardListener : IDisposable
{
    private readonly WardStore store;
    private readonly WardLoader loader;
    private readonly Hook<AgentHousingPortal.Delegates.ReadPacket> hook;

    public WardListener(WardStore store, WardLoader loader)
    {
        this.store = store;
        this.loader = loader;
        hook = Plugin.Interop.HookFromAddress<AgentHousingPortal.Delegates.ReadPacket>(
            AgentHousingPortal.Addresses.ReadPacket.Value, OnReadPacket);
        hook.Enable();
    }

    public void Dispose() => hook.Dispose();

    private void OnReadPacket(AgentHousingPortal* agent, HousingPortalPacket* packet)
    {
        hook.Original(agent, packet);

        // An exception escaping a hook would crash the game.
        try
        {
            if (packet == null)
                return;

            var (district, ward, plots) = WardPacketReader.Read(packet);
            var now = DateTime.UtcNow;
            store.SetWard(district, ward, plots, now);
            loader.OnWardReceived(district, ward, now);
            Plugin.Log.Debug($"Read ward {ward} in {district}: {plots.Count} owned plots");
        }
        catch (Exception ex)
        {
            Plugin.Log.Error(ex, "Could not read the ward's plot list");
        }
    }
}
