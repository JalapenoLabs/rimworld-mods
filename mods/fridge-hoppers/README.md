# Neb's Fridge Hoppers

**[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866243759)**

A RimWorld mod that adds a powered hopper. While it has power, the food inside
stays at -10°C and does not spoil.

It costs 25 steel and 1 component and holds one stack like the vanilla hopper. It
uses 18 W while it holds food and nothing while it is empty. It needs the
nutrient paste and air conditioning research.

Requires **Harmony**. Supports RimWorld 1.6 and 1.7. Safe to add mid-save.
Deconstruct fridge hoppers before removing the mod.

## Works with other paste mods, without patches for them

Paste mods recognise a hopper in one of two ways:

- **The vanilla `isHopper` flag.** The vanilla dispenser and NPDTiers use it.
- **A component patched onto the vanilla hopper by name.** Vanilla Nutrient Paste
  Expanded's grinder does this, so it ignores a new hopper built from scratch,
  even one with the flag.

The fridge hopper inherits from the vanilla hopper itself, which covers both. The
game applies every mod's XML patches before it resolves inheritance, so whatever
another mod adds to the vanilla hopper reaches the fridge hopper too, in any load
order. Vanilla's hopper has no name to inherit from, so `1.6/Patches/Hopper.xml`
gives it one.

At startup the mod also adds a "build fridge hopper" button to every machine that
takes hoppers, found by vanilla's `wantsHopperAdjacent` setting. That is done in
code, not XML, because paste mods patch the same list of buttons and some behave
differently when it already exists.

A mod that checks for the exact vanilla hopper def in its own code would still
ignore the fridge hopper. None of the current paste mods above do.

## How the cooling works

Paste machines look for food lying on the hopper's cell, so the food stays out on
the map, where the game gives it the room's temperature. One Harmony postfix on
`Thing.AmbientTemperature` lowers that for items in a powered fridge hopper.
Spoilage and the "frozen" label both read that property. The hopper never warms
food up, so one inside a colder freezer changes nothing.

Vanilla's hopper-filling job looks for the vanilla hopper only.
`WorkGiver_FillFridgeHopper` is the same job pointed at fridge hoppers.

## Art

The SVG sources are in `Art/assets/fridge-hopper/`. Export them at 128 px:

```shell
for view in north east south; do
  rsvg-convert -w 128 -h 128 "Art/assets/fridge-hopper/$view.svg" \
    -o "Textures/Things/Building/Production/NebFridgeHopper_$view.png"
done
```

## Building

From the monorepo root:

```shell
mage build fridge-hoppers
```

The compiled assembly is written to `1.6/Assemblies/FridgeHoppers.dll`. RimWorld
1.7 loads the `1.6/` folder because the mod has no `1.7/` folder.

## Support

[![Join Jalapeno Labs on Patreon](https://raw.githubusercontent.com/JalapenoLabs/VolcanoidMods/main/branding/patreon-banner.png)](https://www.jalapenolabs.io/patreon)
