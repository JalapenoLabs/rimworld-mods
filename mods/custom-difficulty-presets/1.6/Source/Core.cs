/*************************************************************************
 * Neb's Custom Difficulty Presets — a RimWorld mod by JalapenoLabs.
 *
 * Saves the difficulty you set up on the storyteller page as a named preset,
 * and lists your presets under "Custom..." on that same page.
 *
 * Nothing about difficulty is hand-mapped. A preset records whatever values
 * the running game has, so DLC and modded settings are picked up without an
 * update to this mod.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using HarmonyLib;
using Verse;

namespace CustomDifficultyPresets;

[StaticConstructorOnStartup]
public static class CustomDifficultyPresetsStartup {
    static CustomDifficultyPresetsStartup() {
        new Harmony("jalapenolabs.rimworld.customdifficultypresets").PatchAll();
    }
}
