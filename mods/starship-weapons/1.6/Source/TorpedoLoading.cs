/*************************************************************************
 * Neb's Starship Weapons — hauling torpedoes into the launcher.
 *
 * Ordinary hauling work, so the tubes fill up between fights.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace StarshipWeapons;

[DefOf]
public static class StarshipWeaponsDefOf {
    public static ThingDef StarshipWeapons_PhotonLauncher;
    public static JobDef StarshipWeapons_LoadTorpedoes;

    static StarshipWeaponsDefOf() {
        DefOfHelper.EnsureInitializedInCtor(typeof(StarshipWeaponsDefOf));
    }
}

public class WorkGiver_LoadTorpedoes : WorkGiver_Scanner {
    public override ThingRequest PotentialWorkThingRequest =>
        ThingRequest.ForDef(StarshipWeaponsDefOf.StarshipWeapons_PhotonLauncher);

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override Job JobOnThing(Pawn pawn, Thing thing, bool forced = false) {
        if (thing is not Building_PhotonLauncher launcher
            || launcher.Faction != pawn.Faction
            || launcher.IsForbidden(pawn)
            || launcher.IsBurning()
            || launcher.Map.designationManager.DesignationOn(launcher, DesignationDefOf.Deconstruct) != null
            || !pawn.CanReserve(launcher, ignoreOtherReservations: forced)) {
            return null;
        }

        if (launcher.Magazine.FreeSpace == 0) {
            JobFailReason.Is("StarshipWeapons.TubesFull".Translate());
            return null;
        }

        Thing shells = FindShells(pawn, launcher);
        if (shells == null) {
            JobFailReason.Is("StarshipWeapons.NoShells".Translate());
            return null;
        }

        Job job = JobMaker.MakeJob(StarshipWeaponsDefOf.StarshipWeapons_LoadTorpedoes, launcher, shells);
        job.count = Mathf.Min(launcher.Magazine.FreeSpace, shells.stackCount);
        return job;
    }

    private static Thing FindShells(Pawn pawn, Building_PhotonLauncher launcher) {
        StorageSettings allowed = launcher.Magazine.GetStoreSettings();
        return GenClosest.ClosestThingReachable(
            launcher.Position,
            launcher.Map,
            ThingRequest.ForGroup(ThingRequestGroup.Shell),
            PathEndMode.ClosestTouch,
            TraverseParms.For(pawn),
            validator: shell => !shell.IsForbidden(pawn) && pawn.CanReserve(shell) && allowed.AllowedToAccept(shell));
    }
}

public class JobDriver_LoadTorpedoes : JobDriver {
    private const TargetIndex LauncherIndex = TargetIndex.A;
    private const TargetIndex ShellIndex = TargetIndex.B;

    private const int TicksPerShell = 120;

    private CompTorpedoMagazine Magazine => ((Building_PhotonLauncher)job.GetTarget(LauncherIndex).Thing).Magazine;

    public override bool TryMakePreToilReservations(bool errorOnFailed) {
        return pawn.Reserve(job.GetTarget(LauncherIndex), job, errorOnFailed: errorOnFailed)
            && pawn.Reserve(job.GetTarget(ShellIndex), job, errorOnFailed: errorOnFailed);
    }

    protected override IEnumerable<Toil> MakeNewToils() {
        this.FailOnDespawnedNullOrForbidden(LauncherIndex);
        this.FailOnBurningImmobile(LauncherIndex);

        yield return Toils_Goto.GotoThing(ShellIndex, PathEndMode.ClosestTouch)
            .FailOnDespawnedNullOrForbidden(ShellIndex)
            .FailOnSomeonePhysicallyInteracting(ShellIndex);
        yield return Toils_Haul.StartCarryThing(ShellIndex);
        yield return Toils_Goto.GotoThing(LauncherIndex, PathEndMode.Touch);
        yield return Toils_General.Wait(TicksPerShell * job.count, LauncherIndex)
            .FailOnCannotTouch(LauncherIndex, PathEndMode.Touch)
            .WithProgressBarToilDelay(LauncherIndex);
        yield return Toils_General.Do(LoadCarriedShells);
    }

    private void LoadCarriedShells() {
        Thing carried = pawn.carryTracker.CarriedThing;
        int count = Mathf.Min(carried.stackCount, Magazine.FreeSpace);
        if (count == 0) {
            Log.Warning($"[Starship Weapons] {pawn.LabelShort} brought shells to a launcher that is already full.");
            return;
        }

        Magazine.Load(carried.def, count);
        carried.SplitOff(count).Destroy();
        SoundDefOf.Artillery_ShellLoaded.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));
    }
}
