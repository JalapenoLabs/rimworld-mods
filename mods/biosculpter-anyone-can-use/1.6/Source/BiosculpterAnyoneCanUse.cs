/*************************************************************************
 * Biosculpter Pod - Anyone Can Use, a RimWorld (Ideology) mod by JalapenoLabs.
 *
 * Vanilla "biotunes" a biosculpter pod to whoever last finished a cycle in it:
 * their cycles run faster, and everyone else is locked out for 80 days. This
 * mod adds an Unassign button that releases the pod on demand.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace BiosculpterAnyoneCanUse;

[StaticConstructorOnStartup]
public static class BiosculpterAnyoneCanUseStartup {
    static BiosculpterAnyoneCanUseStartup() {
        new Harmony("jalapenolabs.rimworld.biosculpteranyonecanuse").PatchAll();
    }
}

/// Adds the Unassign button to a biotuned pod's command bar.
[StaticConstructorOnStartup]
[HarmonyPatch(typeof(CompBiosculpterPod), nameof(CompBiosculpterPod.CompGetGizmosExtra))]
public static class CompBiosculpterPod_CompGetGizmosExtra_Patch {
    /// Vanilla's "Set owner" icon: a red X beside a blank name.
    static readonly Texture2D UnassignIcon = ContentFinder<Texture2D>.Get("UI/Commands/AssignOwner");

    public static IEnumerable<Gizmo> Postfix(
        IEnumerable<Gizmo> gizmos,
        CompBiosculpterPod __instance,
        Pawn ___biotunedTo
    ) {
        foreach (Gizmo gizmo in gizmos) {
            yield return gizmo;
        }

        if (___biotunedTo != null) {
            yield return UnassignCommand(__instance, ___biotunedTo);
        }
    }

    static Command_Action UnassignCommand(CompBiosculpterPod pod, Pawn owner) {
        Command_Action command = new Command_Action {
            defaultLabel = "BuildingUnassign".Translate(),
            defaultDesc = "BiosculpterAnyoneCanUse.Desc".Translate(owner.Named("PAWN")),
            icon = UnassignIcon,
            action = () => ConfirmUnassign(pod, owner),
        };

        // Mid-cycle, unassigning would only slow the cycle down: the pod biotunes to its occupant again at the end.
        if (pod.Occupant != null) {
            command.Disable("BiosculpterOccupied".Translate().CapitalizeFirst());
        }

        return command;
    }

    /// Spells out what the owner gives up, since vanilla barely mentions the speed bonus.
    static void ConfirmUnassign(CompBiosculpterPod pod, Pawn owner) {
        // Read from the pod's def, so the number stays right when another mod changes the bonus.
        string bonus = (pod.Props.biotunedCycleSpeedFactor - 1f).ToStringPercent();
        TaggedString text = "BiosculpterAnyoneCanUse.Confirm".Translate(owner.Named("PAWN"), bonus.Named("BONUS"));

        // Vanilla switches this setting off along with the biotuning.
        if (pod.AutoAgeReversal) {
            text += "\n\n" + "BiosculpterAnyoneCanUse.AgeReversal".Translate(owner.Named("PAWN"));
        }

        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
            text,
            () => pod.SetBiotuned(null),
            title: "BiosculpterAnyoneCanUse.Title".Translate()
        ));
    }
}
