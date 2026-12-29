using FFXIVClientStructs.FFXIV.Component.GUI;

namespace WardTagFilter;

/// <summary>The game's "Select Residential Ward" menu.</summary>
public static unsafe class WardMenu
{
    public const string Name = "HousingSelectBlock";

    /// <summary>The aetheryte's list of choices, which can come back when the ward menu closes.</summary>
    private const string ChoicesName = "SelectString";

    private const int SelectWardEvent = 1;

    public static bool IsReady()
    {
        var menu = Plugin.GameGui.GetAddonByName(Name);
        return !menu.IsNull && menu.IsReady && menu.IsVisible;
    }

    /// <summary>Does what clicking a ward in the list does, which makes the game request that ward's plots.</summary>
    public static void SelectWard(int ward)
    {
        var menu = Plugin.GameGui.GetAddonByName(Name);
        if (menu.IsNull || !menu.IsReady)
            return;

        var values = stackalloc AtkValue[2];
        values[0] = new AtkValue { Type = AtkValueType.Int, Int = SelectWardEvent };
        values[1] = new AtkValue { Type = AtkValueType.Int, Int = ward - 1 };
        ((AtkUnitBase*)menu.Address)->FireCallback(2, values, true);
    }

    /// <summary>Cancels a menu, as pressing Escape does. Returns whether it was open.</summary>
    private static bool Cancel(string name)
    {
        var menu = Plugin.GameGui.GetAddonByName(name);
        if (menu.IsNull || !menu.IsReady || !menu.IsVisible)
            return false;

        ((AtkUnitBase*)menu.Address)->Close(true);
        return true;
    }

    /// <summary>Cancels the ward menu or, once that is gone, the aetheryte's list of choices.</summary>
    public static void CancelOne()
    {
        if (!Cancel(Name))
            Cancel(ChoicesName);
    }
}
