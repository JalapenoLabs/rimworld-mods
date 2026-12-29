# Neb's Always Strip Before Butchering

**[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866069629)**

A RimWorld mod that makes colonists strip a person's body before they butcher it.

In the base game the body stays dressed until butchering is finished. With this
mod, its clothes, weapons and inventory drop beside the table as soon as the body
is on it. If the butcher is interrupted, the clothes are already off.

Requires **Harmony**. Supports RimWorld 1.6 and 1.7. Safe to add or remove
mid-save.

## How it works

One Harmony postfix on `Toils_Recipe.DoRecipeWork`, the step where a colonist
works on a bill, runs vanilla's own `Corpse.Strip()` just before the work starts.

- **People only.** The body has to be humanlike and have something to strip.
- **Any butchering recipe.** It checks for the `Butchery` product type, not for a
  recipe name, so modded recipes and workbenches are covered.
- **No extra work time**, the same as vanilla's strip at the end.
- **Pending strip orders are cleared**, so an interrupted body does not keep a
  strip marker with nothing left to strip.

The work step is patched and not `JobDriver_DoBill`, because mods such as Common
Sense replace that job's list of steps but still use this one.

## Building

From the monorepo root:

```shell
mage build always-strip-before-butchering
```

The compiled assembly is written to `1.6/Assemblies/AlwaysStripBeforeButchering.dll`.
RimWorld 1.7 loads the `1.6/` folder because the mod has no `1.7/` folder.

## Support

[![Join Jalapeno Labs on Patreon](https://raw.githubusercontent.com/JalapenoLabs/VolcanoidMods/main/branding/patreon-banner.png)](https://www.jalapenolabs.io/patreon)
