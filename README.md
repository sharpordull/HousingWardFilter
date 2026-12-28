# Ward Tag Filter

A [Dalamud](https://github.com/goatcorp/Dalamud) plugin for FINAL FANTASY XIV that filters residential ward plots by estate tag, such as Photo Studio, Café or Library.

## Use

1. At a city aetheryte, choose **Residential District Aethernet**, then **Go to specified ward**. The filter window opens beside the menu.
2. Pick one or more tags.
3. Click through the wards. Matching plots build up in one list. Hover over the "wards loaded" text to see which wards are left.

You can also show only estates that are open to visitors, or only plots that have every selected tag. `/wardtags` shows or hides the window.

## Good to know

- The game only sends a ward's plots when you click that ward, so the list covers the wards you have clicked. The plugin never requests wards for you.
- Results are kept until the plugin or game restarts. Click a ward again to refresh it.
- Third-party plugins are against the game's terms of service. Use at your own risk.

## Install a development build

1. Get the built files: open the latest run under **Actions** and download the `WardTagFilter` artifact, or build it yourself as below. Unzip it into a folder you will keep.
2. In game, open `/xlsettings`, then **Experimental**, and add the full path of `WardTagFilter.dll` under **Dev Plugin Locations**. Save.
3. Open `/xlplugins`, then **Dev Tools > Installed Dev Plugins**, and enable Ward Tag Filter.

## Build

You need the .NET 10 SDK, and XIVLauncher must have run the game with Dalamud at least once.

```
dotnet build -c Release
```

The output is in `WardTagFilter/bin/x64/Release`.
