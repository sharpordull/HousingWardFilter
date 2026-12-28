using System;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Game.Network;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace WardTagFilter;

/// <summary>Records each ward's plot list as the game receives it. Read-only: nothing is sent or changed.</summary>
public sealed unsafe class WardListener : IDisposable
{
    private readonly WardStore store;
    private readonly Hook<AgentHousingPortal.Delegates.ReadPacket> hook;

    public WardListener(WardStore store)
    {
        this.store = store;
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
            store.SetWard(district, ward, plots);
            Plugin.Log.Debug($"Read ward {ward} in {district}: {plots.Count} owned plots");
        }
        catch (Exception ex)
        {
            Plugin.Log.Error(ex, "Could not read the ward's plot list");
        }
    }
}
