# Ward Tag Filter

A [Dalamud](https://github.com/goatcorp/Dalamud) plugin for FINAL FANTASY XIV that filters residential ward plots by estate tag, such as Photo Studio, Café or Library.

## Use

1. At a city aetheryte, choose **Residential District Aethernet**, then **Go to specified ward**. The filter window opens beside the menu.
2. Pick one or more tags.
3. Click through the wards, or press **Load missing or old wards** to have the plugin step through them. Matching plots build up in one list.

You can also show only estates that are open to visitors, or only plots that have every selected tag. `/wardtags` shows or hides the window.

## Go to a plot

Right-click a plot in the list and choose **Go to plot** to travel there and run up to it. This needs the [Lifestream](https://github.com/NightmareXIV/Lifestream) plugin, which does the travelling and follows its own settings. It closes the ward menu first, and changes world if the plot is on another one. Press **Stop** in the window to cancel.

## Themes

Choose a theme under **Options**. It applies straight away, only to this plugin's window, and you can change it whenever you like.

- **Same as Dalamud** (default) keeps your own Dalamud style.
- **Dark, Light, Classic FF, Clear Blue, Clear White, Clear Green, Clear Grey** and **Clear Pink** are based on the game's own themes.
- **Glitter** adds twinkling stars and drifting glitter. Turn off **Animate the glitter** for a still version.

## Good to know

- The game only sends a ward's plots when that ward is selected, so the list covers the wards that have been loaded.
- The load button selects wards in the game menu for you, about one per second. That is automation and sends requests to the server, so it carries more risk than clicking yourself. The plugin sends nothing unless you press it, and closing the menu stops it.
- **Go to plot** moves your character for you. That is automation too, with the same kind of risk. It only starts when you choose it.
- Loaded wards, including plot owners' names, are saved on your computer in the plugin's config folder. The **Updated** column shows how old each entry is. Wards older than 24 hours count as old; change this under **Options**, where you can also delete the saved data.
- Third-party plugins are against the game's terms of service. Use at your own risk.

## Install

1. In game, open `/xlsettings`, then **Experimental**.
2. Under **Custom Plugin Repositories**, paste this link, press **+**, and save:

   ```
   https://raw.githubusercontent.com/sharpordull/HousingWardFilter/main/repo.json
   ```
3. Open `/xlplugins`, search for **Ward Tag Filter**, and install it.
