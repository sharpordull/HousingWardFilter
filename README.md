# Ward Tag Filter

A [Dalamud](https://github.com/goatcorp/Dalamud) plugin for FINAL FANTASY XIV that filters residential ward plots by estate tag, such as Photo Studio, Café or Library.

## Use

1. At a city aetheryte, choose **Residential District Aethernet**, then **Go to specified ward**. The filter window opens beside the menu.
2. Pick one or more tags.
3. Click through the wards, or press **Load missing or old wards** to have the plugin step through them. Matching plots build up in one list.

You can also show only estates that are open to visitors, or only plots that have every selected tag. `/wardtags` shows or hides the window.

## Good to know

- The game only sends a ward's plots when that ward is selected, so the list covers the wards that have been loaded.
- The load button selects wards in the game menu for you, about one per second. That is automation and sends requests to the server, so it carries more risk than clicking yourself. The plugin sends nothing unless you press it, and closing the menu stops it.
- Loaded wards, including plot owners' names, are saved on your computer in the plugin's config folder. The **Updated** column shows how old each entry is. Wards older than 24 hours count as old; change this under **Options**, where you can also delete the saved data.
- Third-party plugins are against the game's terms of service. Use at your own risk.

## Install

1. In game, open `/xlsettings`, then **Experimental**.
2. Under **Custom Plugin Repositories**, paste this link, press **+**, and save:

   ```
   https://raw.githubusercontent.com/sharpordull/HousingWardFilter/main/repo.json
   ```
3. Open `/xlplugins`, search for **Ward Tag Filter**, and install it.

## Build

You need the .NET 10 SDK, and XIVLauncher must have run the game with Dalamud at least once.

```
dotnet build -c Release
```

The output is in `WardTagFilter/bin/x64/Release`.

## Release

1. Set the new version in both `WardTagFilter/WardTagFilter.csproj` and `repo.json`, and push to `main`.
2. On GitHub, open **Actions > Release** and choose **Run workflow**. It builds the plugin and publishes the release.
