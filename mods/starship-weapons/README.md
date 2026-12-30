# Neb's Starship Weapons

**[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866257186)**

![Neb's Starship Weapons](About/Preview.png)

A RimWorld mod that arms an Odyssey gravship from the inside. Phasers and photon
torpedoes sit in the middle of the ship and fire out over the hull, in place of
turrets and mortars around the edge.

Requires **Odyssey** and **Harmony**. Supports RimWorld 1.6 and 1.7.

## The weapons

| | Phaser array | Photon launcher |
| --- | --- | --- |
| Size | 2 x 2 | 2 x 3 |
| Crew | One gunner, the whole time | None. Haulers load it ahead of time |
| Fires at | Targets it finds, or one you order | Only what you order, one salvo per order |
| Range | 30 cells to the whole map | 30 cells to the whole map |
| Blocked by | Walls and rock beyond the ship | Mountain roofs |
| Hits | About 2 burns of 24 damage on each cell of a 5-cell sweep | 80 damage over 3.9 cells for each photon torpedo |
| Accuracy | Up to 4 cells of drift for a poor shooter | Lands within 4 cells. A mortar's is 9 |
| Recharge | 14 s, plus 3 s to warm up | 12 s, plus 3 s to warm up |
| Power | 1500 W manned, 100 W idle | 250 W |
| Per ship | 4 | 2 |

- Neither weapon can hit its own ship. A phaser beam passes over it, and a
  torpedo never comes down on it.
- Both work in space, where mortars don't.
- The launcher holds six rounds: photon torpedoes, mortar shells or a mix. They
  fire in the order they were loaded. The **Shells** tab sets what it accepts.
- Photon torpedoes are made at a fabrication bench from 10 plasteel, 4 uranium,
  20 chemfuel and a component. Ordinary mortars can't fire them.

## Ship battle mods

**Hard Burn.** Both weapons take part in its battles and cover every direction.
A phaser needs someone manning it, or posted to it as a gunner in Hard Burn's crew
posts. The launcher fires what is in its tubes, and the warhead matters: photon,
EMP and antigrain each do something different, and smoke only dents the hull.

**Save Our Ship 2.** Its battles only accept its own turret class, so its ships
get a separate phaser turret, wired to the heat network and fired from the bridge
like its other turrets. Its own torpedo launchers accept photon torpedoes. The two
weapons above are for gravships.

## Building

From the monorepo root:

```shell
mage build starship-weapons
```

The compiled assembly is written to `1.6/Assemblies/StarshipWeapons.dll`. RimWorld
1.7 loads the `1.6/` folder because the mod has no `1.7/` folder.

The beam's path is plain maths, with tests that run without the game (.NET 10):

```shell
dotnet test mods/starship-weapons/Tests
```

`Art/export.sh` renders the sprites from their SVG sources. The phaser's beam and
all the sounds are the game's own, tinted or layered in `PhaserEffects.xml`. With
Biotech the phaser uses the Tesseron's sound, and without it Odyssey's beam repeater.

## Support

[![Join Jalapeno Labs on Patreon](https://raw.githubusercontent.com/JalapenoLabs/VolcanoidMods/main/branding/patreon-banner.png)](https://www.jalapenolabs.io/patreon)
