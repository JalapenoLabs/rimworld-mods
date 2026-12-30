/*************************************************************************
 * Neb's Starship Weapons — a RimWorld mod by JalapenoLabs.
 *
 * Phasers and photon torpedoes for Odyssey gravships. Both sit inside the hull
 * and fire over it, in place of turrets and mortars around the edge.
 *
 * This file holds what the two weapons share: knowing which cells belong to
 * their own ship, so they can fire across it and never at it.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using RimWorld;
using Verse;

namespace StarshipWeapons;

/// The gravship a weapon is mounted on.
internal static class ShipHull {
    /// False when the weapon has no link to a grav engine. That happens off the ship, and past the limit per ship.
    public static bool TryGetCells(Thing weapon, out HashSet<IntVec3> cells) {
        cells = weapon.TryGetComp<CompGravshipFacility>()?.engine?.ValidSubstructure;
        return cells != null;
    }

    public static bool Contains(Thing weapon, IntVec3 cell) {
        return TryGetCells(weapon, out HashSet<IntVec3> cells) && cells.Contains(cell);
    }

    /// Where a beam aimed at a cell stops. It leaves through the top of the ship, so nothing aboard blocks it.
    /// Past the hull it flies level, and the first wall or rock face in the way takes the hit.
    public static IntVec3 BeamEnd(Thing weapon, IntVec3 aimCell) {
        Map map = weapon.Map;
        TryGetCells(weapon, out HashSet<IntVec3> hull);

        IntVec3 lastCell = weapon.Position;
        foreach (IntVec3 cell in GenSight.PointsOnLineOfSight(weapon.Position, aimCell)) {
            if (!cell.InBounds(map)) {
                break;
            }

            lastCell = cell;
            bool isOwnShip = hull?.Contains(cell) ?? false;
            if (!isOwnShip && !cell.CanBeSeenOverFast(map)) {
                break;
            }
        }
        return lastCell;
    }
}

public abstract class Building_ShipWeapon : Building_TurretGun {
    public override void OrderAttack(LocalTargetInfo target) {
        if (target.IsValid && ShipHull.Contains(this, target.Cell)) {
            Messages.Message(
                "StarshipWeapons.TargetOnOwnShip".Translate(),
                this,
                MessageTypeDefOf.RejectInput,
                historical: false);
            return;
        }

        base.OrderAttack(target);
    }

    /// Called as the gravship takes off. A target is a place on this map and would be somewhere random on the next, so
    /// the order is dropped, along with any shot that was partway through.
    public override void PreSwapMap() {
        base.PreSwapMap();
        forcedTarget = LocalTargetInfo.Invalid;

        // Resetting a verb also forgets who to tell when a burst ends, and without that the weapon never recharges.
        AttackVerb.Reset();
        AttackVerb.castCompleteCallback = BurstComplete;
    }

    protected override void BeginBurst() {
        // While the weapon warmed up, the target may have boarded the ship or come inside the minimum range.
        if (!AttackVerb.CanHitTarget(CurrentTarget)) {
            OrderAttack(LocalTargetInfo.Invalid);
            return;
        }

        base.BeginBurst();
    }
}

public abstract class Verb_ShipWeapon : Verb {
    public override bool Available() {
        return base.Available() && ShipHull.TryGetCells(caster, out _);
    }

    public override bool CanHitTarget(LocalTargetInfo target) {
        return base.CanHitTarget(target) && !ShipHull.Contains(caster, target.Cell);
    }
}
