/*************************************************************************
 * Biosculpter Pod - Anyone Can Use, a RimWorld (Ideology) mod by JalapenoLabs.
 *
 * Vanilla "biotunes" a biosculpter pod to whoever last finished a cycle in it,
 * locking everyone else out for 80 days. This mod keeps every pod untuned.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using HarmonyLib;
using RimWorld;
using Verse;

namespace BiosculpterAnyoneCanUse;

[StaticConstructorOnStartup]
public static class BiosculpterAnyoneCanUseStartup {
    static BiosculpterAnyoneCanUseStartup() {
        new Harmony("jalapenolabs.rimworld.biosculpteranyonecanuse").PatchAll();
    }
}

/// Every change of a pod's owner goes through SetBiotuned, so clearing its argument covers both cases:
/// - A finished cycle no longer tunes the pod to its occupant.
/// - Loading a save re-applies each pod's saved owner through this same method, so pods that were tuned
///   before the mod was added are released on load, with vanilla's own cleanup.
[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.SetBiotuned))]
public static class CompBiosculpterPod_SetBiotuned_Patch {
    public static void Prefix(ref Pawn newBiotunedTo) {
        newBiotunedTo = null;
    }
}

/// An untuned pod's inspect pane reads "Cycle: medic (and biotuning)" while it runs, which is no longer true.
[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CompInspectStringExtra))]
public static class CompBiosculpterPod_CompInspectStringExtra_Patch {
    public static void Postfix(ref string __result) {
        // Vanilla returns null when a pod has nothing to report.
        // Removing the translated text, rather than overriding its key, works in every language.
        __result = __result?.Replace(" " + "BiosculpterPodCycleWillBiotune".Translate(), "");
    }
}
