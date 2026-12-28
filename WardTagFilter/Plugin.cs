using System;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using WardTagFilter.Windows;

namespace WardTagFilter;

public sealed class Plugin : IDalamudPlugin
{
    /// <summary>Internal name of the "Select Residential Ward" menu.</summary>
    public const string WardMenuName = "HousingSelectBlock";

    private const string CommandName = "/wardtags";

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager Commands { get; private set; } = null!;
    [PluginService] internal static IDataManager Data { get; private set; } = null!;
    [PluginService] internal static IGameInteropProvider Interop { get; private set; } = null!;
    [PluginService] internal static IAddonLifecycle AddonLifecycle { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private readonly Configuration config;
    private readonly WindowSystem windows = new("WardTagFilter");
    private readonly MainWindow mainWindow;
    private readonly WardListener listener;

    public Plugin()
    {
        config = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        var store = new WardStore();

        // First, because it throws if a game patch moved the function. Nothing needs undoing at this point.
        listener = new WardListener(store);

        mainWindow = new MainWindow(config, store);
        windows.AddWindow(mainWindow);

        Commands.AddHandler(CommandName, new CommandInfo((_, _) => mainWindow.Toggle())
        {
            HelpMessage = "Show or hide the ward tag filter.",
        });

        PluginInterface.UiBuilder.Draw += windows.Draw;
        PluginInterface.UiBuilder.OpenMainUi += mainWindow.Toggle;
        AddonLifecycle.RegisterListener(AddonEvent.PostSetup, WardMenuName, OnWardMenuOpened);
        AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, WardMenuName, OnWardMenuClosed);
    }

    public void Dispose()
    {
        AddonLifecycle.UnregisterListener(AddonEvent.PostSetup, WardMenuName, OnWardMenuOpened);
        AddonLifecycle.UnregisterListener(AddonEvent.PreFinalize, WardMenuName, OnWardMenuClosed);
        PluginInterface.UiBuilder.OpenMainUi -= mainWindow.Toggle;
        PluginInterface.UiBuilder.Draw -= windows.Draw;
        Commands.RemoveHandler(CommandName);
        windows.RemoveAllWindows();
        listener.Dispose();
    }

    private void OnWardMenuOpened(AddonEvent type, AddonArgs args)
    {
        if (config.OpenWithWardMenu)
            mainWindow.IsOpen = true;
    }

    private void OnWardMenuClosed(AddonEvent type, AddonArgs args)
    {
        if (config.OpenWithWardMenu)
            mainWindow.IsOpen = false;
    }
}
