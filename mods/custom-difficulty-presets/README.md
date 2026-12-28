# Neb's Custom Difficulty Presets

**[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865459862)**

![Presets on the storyteller page](Art/workshop-page/storyteller-page.png)

A RimWorld mod that saves the difficulty you set up on the storyteller page as
a named preset, so you can reuse it in every game.

- Presets are listed under **Custom...** on the storyteller page. Click one to
  apply it.
- **Save preset...** sits beside "Set to standard playstyle...", which shows
  while Custom is selected.
- **Manage presets...** sits next to it, and in the page's header.
- The manage window loads, renames and deletes presets.

![The manage window](Art/workshop-page/manage-presets.png)

Works on the new-game page and on the in-game storyteller page. Requires
**Harmony**. Supports RimWorld 1.6 and 1.7. Safe to add or remove at any time.

## What a preset includes

Nothing about difficulty is hand-mapped, so DLC and modded settings are picked
up without an update to this mod.

| Source | How it is captured |
| --- | --- |
| Base game and DLC | Every field on the game's `Difficulty` class, Anomaly playstyle included |
| Mods that add values to `Difficulty` | The game's own `Difficulty.ExposeData`, which those mods patch |
| Mods that add to the storyteller page | All of their mod settings. They are found by their Harmony patches on the page |

Fields are recorded by name as well as through `ExposeData`, because the game
can forget one: RimWorld 1.7 never saves `childShamblersAllowed`.

Hard Burn is an example of the last row. It keeps its difficulty in its own mod
settings, next to unrelated ones such as sound volume. Nothing marks which of
them are about difficulty, so applying a preset restores all of them. The save
button's tooltip names the mods this applies to.

Not included:

- The storyteller, and the reload or commitment mode.
- Mods with difficulty settings that neither touch `Difficulty` nor add
  anything to the storyteller page.

When a preset is loaded:

- a setting it has never seen, such as one from a newer DLC, gets the value of
  "Strive to survive", which is also where the game starts "Custom..."
- settings of a mod that is no longer active are skipped

## Files

Each preset is an XML file in the `DifficultyPresets` folder of RimWorld's save
data folder, next to `Scenarios` and `Xenotypes`. Copy a file there to share a
preset.

## Building

From the monorepo root:

```shell
mage build custom-difficulty-presets
```

The compiled assembly is written to `1.6/Assemblies/CustomDifficultyPresets.dll`.
RimWorld 1.7 loads the `1.6/` folder because the mod has no `1.7/` folder.

## Support

[![Join Jalapeno Labs on Patreon](https://raw.githubusercontent.com/JalapenoLabs/VolcanoidMods/main/branding/patreon-banner.png)](https://www.jalapenolabs.io/patreon)
