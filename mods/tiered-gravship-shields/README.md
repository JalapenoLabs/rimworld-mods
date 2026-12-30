# Neb's Tiered Gravship Shields

**[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866243593)**

A RimWorld mod that adds two stronger gravship shield generators, found as rare
gravship upgrades. The vanilla generator becomes tier 1.

Requires the **Odyssey** DLC. Supports RimWorld 1.6 and 1.7. Safe to add to an
existing save.

| Tier | Shield points | Radius | Power | Shield color | Share of upgrade rewards |
|------|---------------|--------|-------|--------------|--------------------------|
| 1 (vanilla) | 500 | 24.9 | 200 W | Grey | 23% |
| 2 | 1,000 | 32.9 | 400 W | Blue | 9% |
| 3 | 2,000 | 40.9 | 800 W | Amber | 3.5% |

Every tier charges from empty in about 7.5 in-game hours.

## How it works

The mod is XML only.

- **One shared base def.** `TieredGravshipShieldBase` holds what the tiers have in
  common. Each tier adds its power and shield comps.
- **Engine link.** A grav engine only links to the parts it lists, and an unlinked
  shield can't charge or activate. The patch adds both tiers to every engine that
  lists the vanilla generator, engines from other mods included.
- **Rewards.** `Reward_GravshipUpgrade` lists exact items and ignores trade tags, so
  the patch adds both tiers to it. Quests use that list, and so do the sealed upgrade
  containers on orbital platforms and in ancient reactors.
- **Two per tier.** The game counts `maxSimultaneous` per def, so the limit is two
  generators of each tier and not two in total.
- **Radius.** Vanilla substructure reaches at most 35.8 tiles from the grav engine: a grav
  field extender sits up to 18.9 tiles away and adds 16.9. Tier 3 covers that when it
  stands near the engine.
- **Charge time.** The game's code adds 2 points per interval, and the interval is set
  in the def: 75 ticks in vanilla, 38 for tier 2 and 19 for tier 3. The bigger shields
  fill in the same time, and drain in the same time without power.

## Art

Sources are SVG files in `Art/`. See `Art/style-guide.md` for the rules and the
export commands.

## Building

There is no code to compile. RimWorld 1.7 loads the `1.6/` folder because the mod has
no `1.7/` folder.

## Support

[![Join Jalapeno Labs on Patreon](https://raw.githubusercontent.com/JalapenoLabs/VolcanoidMods/main/branding/patreon-banner.png)](https://www.jalapenolabs.io/patreon)
