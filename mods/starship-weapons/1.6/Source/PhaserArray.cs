/*************************************************************************
 * Neb's Starship Weapons — the phaser array.
 *
 * A crewed beam weapon. It reuses the beam settings the game gives the Tesseron
 * (beamWidth, beamDamageDef and so on), but the game's own beam verb stops at the
 * first wall, which here would be the ship around it.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace StarshipWeapons;

public class Building_PhaserArray : Building_ShipWeapon {
    protected override void Tick() {
        base.Tick();

        // The array only charges while someone is at the controls.
        CompProperties_Power power = powerComp.Props;
        powerComp.PowerOutput = mannableComp.MannedNow
            ? -power.PowerConsumption
            : -power.idlePowerDraw;
    }

    public override LocalTargetInfo TryFindNewTarget() {
        Pawn gunner = mannableComp.ManningPawn;
        if (gunner == null) {
            return LocalTargetInfo.Invalid;
        }

        const TargetScanFlags flags = TargetScanFlags.NeedThreat | TargetScanFlags.NeedAutoTargetable;
        return (Thing)AttackTargetFinder.BestShootTargetFromCurrentPosition(gunner, flags, IsWorthFiringAt);
    }

    private bool IsWorthFiringAt(Thing target) {
        if (target is Pawn pawn && (pawn.IsPrisonerOfColony || pawn.Faction == Faction)) {
            return false;
        }

        IntVec3 beamEnd = ShipHull.BeamEnd(this, target.Position);
        return target.OccupiedRect().Contains(beamEnd) && !ShipHull.Contains(this, beamEnd);
    }
}

public class Verb_PhaserBeam : Verb_ShipWeapon {
    /// Offsets from the middle of the sweep, one for each time the beam burns.
    private List<Vector3> sweep = new List<Vector3>();

    /// Follows the target, and stays where the target was last seen if it dies or leaves partway through.
    private Vector3 sweepCenter;
    private Vector3 drift;
    private int sweepTicks;

    private MoteDualAttached beam;
    private Effecter impact;
    private Sustainer sound;

    protected override int ShotsPerBurst => BurstShotCount;

    private Pawn Gunner => caster.TryGetComp<CompMannable>()?.ManningPawn;

    private Vector3 BeamPoint {
        get {
            float progress = sweepTicks / (float)TicksBetweenBurstShots;
            int step = Mathf.Clamp((int)progress, 0, sweep.Count - 2);
            return sweepCenter + drift + Vector3.Lerp(sweep[step], sweep[step + 1], progress - step);
        }
    }

    public override float? AimAngleOverride {
        get {
            if (state != VerbState.Bursting) {
                return null;
            }
            return (BeamPoint - caster.DrawPos).AngleFlat();
        }
    }

    public override void WarmupComplete() {
        sweepTicks = 0;
        sweepCenter = currentTarget.CenterVector3;
        sweep = PlanSweep(sweepCenter, isReversed: Rand.Bool);
        drift = Rand.InsideUnitCircleVec3 * DriftRadius();
        beam = null;
        sound = verbProps.soundCastBeam?.TrySpawnSustainer(SoundInfo.InMap(caster, MaintenanceType.PerTick));

        base.WarmupComplete();
    }

    protected override bool TryCastShot() {
        lastShotTick = Find.TickManager.TicksGame;

        IntVec3 cell = ShipHull.BeamEnd(caster, BeamPoint.ToIntVec3());
        if (!ShipHull.Contains(caster, cell)) {
            Burn(cell);
        }
        return true;
    }

    public override void BurstingTick() {
        sweepTicks++;
        if (currentTarget.HasThing && currentTarget.Thing.Spawned) {
            sweepCenter = currentTarget.CenterVector3;
        }

        Vector3 end = BeamPoint;
        IntVec3 endCell = ShipHull.BeamEnd(caster, end.ToIntVec3());
        if (endCell != end.ToIntVec3()) {
            end = endCell.ToVector3Shifted();
        }

        DrawBeam(end, endCell);
        sound?.Maintain();

        if (state != VerbState.Bursting) {
            impact.Cleanup();
            impact = null;
        }
    }

    private void DrawBeam(Vector3 end, IntVec3 endCell) {
        Map map = caster.Map;
        TargetInfo source = new TargetInfo(caster.Position, map);
        TargetInfo target = new TargetInfo(endCell, map);
        Vector3 emitter = caster.DrawPos + (end - caster.DrawPos).Yto0().normalized * verbProps.beamStartOffset;
        Vector3 sourceOffset = emitter - caster.Position.ToVector3Shifted();
        Vector3 targetOffset = end - endCell.ToVector3Shifted();

        // The mote and the impact are not saved, so a game loaded partway through a sweep needs new ones.
        if (beam == null || beam.Destroyed) {
            beam = MoteMaker.MakeInteractionOverlay(
                verbProps.beamMoteDef,
                source,
                target,
                sourceOffset,
                targetOffset);
        }
        beam.UpdateTargets(source, target, sourceOffset, targetOffset);
        beam.Maintain();

        impact ??= verbProps.beamEndEffecterDef.Spawn(endCell, map, targetOffset);
        impact.offset = targetOffset;
        impact.EffectTick(target, TargetInfo.Invalid);

        if (Rand.Chance(verbProps.beamFleckChancePerTick)) {
            FleckMaker.Static(end, map, verbProps.beamGroundFleckDef);
        }
    }

    private void Burn(IntVec3 cell) {
        Map map = caster.Map;
        DamageDef damage = verbProps.beamDamageDef;
        ThingDef weapon = EquipmentSource.def;
        Thing instigator = (Thing)Gunner ?? caster;
        float angle = (cell - caster.Position).AngleFlat;

        // Copied, because damage can destroy things and the game reuses the list it returns.
        List<Thing> victims = VerbUtility
            .ThingsToHit(cell, map, thing => thing.Spawned && !CoverUtility.ThingCovered(thing, map))
            .ToList();
        foreach (Thing victim in victims) {
            BattleLogEntry_RangedImpact log = new BattleLogEntry_RangedImpact(
                instigator,
                victim,
                currentTarget.Thing,
                weapon,
                null,
                null);
            Find.BattleLog.Add(log);

            DamageInfo hit = new DamageInfo(
                damage,
                damage.defaultDamage,
                damage.defaultArmorPenetration,
                angle,
                instigator,
                null,
                weapon,
                DamageInfo.SourceCategory.ThingOrUnknown,
                currentTarget.Thing);
            victim.TakeDamage(hit).AssociateWithLog(log);

            if (!victim.Destroyed && victim.CanEverAttachFire() && Rand.Chance(verbProps.beamChanceToAttachFire)) {
                victim.TryAttachFire(verbProps.beamFireSizeRange.RandomInRange, instigator);
            }
        }

        if (Rand.Chance(verbProps.beamChanceToStartFire)) {
            FireUtility.TryStartFireIn(cell, map, verbProps.beamFireSizeRange.RandomInRange, instigator);
        }
    }

    private List<Vector3> PlanSweep(Vector3 target, bool isReversed) {
        Vector3 toward = target - caster.DrawPos;
        return BeamSweep
            .Plan(toward.x, toward.z, verbProps.beamWidth, verbProps.beamCurvature, ShotsPerBurst, isReversed)
            .Select(point => new Vector3(point.X, 0f, point.Z))
            .ToList();
    }

    private float DriftRadius() {
        float accuracy = Gunner?.GetStatValue(StatDefOf.ShootingAccuracyPawn)
            ?? caster.GetStatValue(StatDefOf.ShootingAccuracyTurret);
        float distance = (currentTarget.Cell - caster.Position).LengthHorizontal;
        return BeamSweep.DriftRadius(accuracy, distance, verbProps.beamMaxDeviation);
    }

    /// Outlines what the sweep would burn. With a wall in the way, that is the wall and not the target.
    public override void DrawHighlight(LocalTargetInfo target) {
        base.DrawHighlight(target);
        if (!target.IsValid || !CanHitTarget(target)) {
            return;
        }

        List<IntVec3> burnedCells = PlanSweep(target.CenterVector3, isReversed: false)
            .Select(offset => ShipHull.BeamEnd(caster, (target.CenterVector3 + offset).ToIntVec3()))
            .Distinct()
            .ToList();
        GenDraw.DrawFieldEdges(burnedCells, verbProps.highlightColor ?? Color.white);
    }

    public override void ExposeData() {
        base.ExposeData();
        Scribe_Collections.Look(ref sweep, "sweep", LookMode.Value);
        Scribe_Values.Look(ref sweepCenter, "sweepCenter");
        Scribe_Values.Look(ref drift, "drift");
        Scribe_Values.Look(ref sweepTicks, "sweepTicks");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) {
            sweep ??= new List<Vector3>();
        }
    }
}
