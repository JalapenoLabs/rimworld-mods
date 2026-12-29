/*************************************************************************
 * Neb's Always Strip Before Butchering, a RimWorld mod by JalapenoLabs.
 *
 * Vanilla leaves a body dressed until butchering finishes. This mod strips
 * it as soon as it is on the table, before the first cut.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace AlwaysStripBeforeButchering;

[StaticConstructorOnStartup]
public static class AlwaysStripBeforeButcheringStartup {
    static AlwaysStripBeforeButcheringStartup() {
        new Harmony("jalapenolabs.rimworld.alwaysstripbeforebutchering").PatchAll();
    }
}

/// Strips the body when the work step of a butchering bill begins, which is right after it is put on the table.
///
/// This patches the work step and not JobDriver_DoBill, because mods such as Common Sense replace that job's list of
/// steps but still use this one.
[HarmonyPatch(typeof(Toils_Recipe), nameof(Toils_Recipe.DoRecipeWork))]
public static class Toils_Recipe_DoRecipeWork_Patch {
    public static void Postfix(Toil __result) {
        __result.AddPreInitAction(() => StripBodiesToButcher(__result.actor.CurJob));
    }

    static void StripBodiesToButcher(Job job) {
        bool isButchering = job.RecipeDef.specialProducts?.Contains(SpecialProductType.Butchery) ?? false;
        if (!isButchering || job.placedThings == null) {
            return;
        }

        foreach (ThingCountClass placed in job.placedThings) {
            if (placed.thing is not Corpse { InnerPawn.RaceProps.Humanlike: true } body || !body.AnythingToStrip()) {
                continue;
            }

            body.Strip();

            // If butchering is interrupted the body stays, and a pending strip order would have nothing left to do.
            body.MapHeld.designationManager.DesignationOn(body, DesignationDefOf.Strip)?.Delete();
        }
    }
}
