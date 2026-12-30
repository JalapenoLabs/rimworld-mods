/*************************************************************************
 * Neb's Starship Weapons — the photon launcher.
 *
 * Needs no gunner. Haulers load its tubes ahead of time, and it fires one salvo
 * each time the player orders one. It never picks a target by itself, so loaded
 * torpedoes stay loaded until they are wanted.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace StarshipWeapons;

public class Building_PhotonLauncher : Building_ShipWeapon {
    private int salvoSize = 2;

    public CompTorpedoMagazine Magazine { get; private set; }

    public int SalvoSize => salvoSize;

    protected override bool CanSetForcedTarget => Faction == Faction.OfPlayer;

    public override void SpawnSetup(Map map, bool respawningAfterLoad) {
        base.SpawnSetup(map, respawningAfterLoad);
        Magazine = GetComp<CompTorpedoMagazine>();
    }

    public override LocalTargetInfo TryFindNewTarget() {
        return LocalTargetInfo.Invalid;
    }

    public override void OrderAttack(LocalTargetInfo target) {
        if (target.IsValid && Magazine.IsEmpty) {
            Messages.Message(
                "StarshipWeapons.TubesEmpty".Translate(LabelShort),
                this,
                MessageTypeDefOf.RejectInput,
                historical: false);
            return;
        }

        base.OrderAttack(target);
    }

    protected override void BurstComplete() {
        base.BurstComplete();

        // One order is one salvo.
        OrderAttack(LocalTargetInfo.Invalid);
    }

    public override IEnumerable<Gizmo> GetGizmos() {
        foreach (Gizmo gizmo in base.GetGizmos()) {
            if (gizmo is Command_VerbTarget fire) {
                fire.defaultLabel = "StarshipWeapons.Fire".Translate();
                fire.defaultDesc = "StarshipWeapons.FireDesc".Translate();
                if (Magazine.IsEmpty) {
                    fire.Disable("StarshipWeapons.TubesEmpty".Translate(LabelShort));
                }
            }
            yield return gizmo;
        }

        if (Faction != Faction.OfPlayer) {
            yield break;
        }

        yield return new Command_Action {
            defaultLabel = "StarshipWeapons.Salvo".Translate(salvoSize),
            defaultDesc = "StarshipWeapons.SalvoDesc".Translate(),
            icon = StarshipWeaponsTextures.Salvo,
            action = OpenSalvoMenu,
        };
    }

    private void OpenSalvoMenu() {
        List<FloatMenuOption> options = Enumerable
            .Range(1, Magazine.Props.capacity)
            .Select(size => new FloatMenuOption(size.ToString(), () => SetSalvoSize(size)))
            .ToList();
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// Changes every selected launcher, because the game shows one button for all of them.
    private static void SetSalvoSize(int size) {
        foreach (Building_PhotonLauncher launcher in Find.Selector.SelectedObjects.OfType<Building_PhotonLauncher>()) {
            launcher.salvoSize = size;
        }
    }

    public override void ExposeData() {
        base.ExposeData();
        Scribe_Values.Look(ref salvoSize, "salvoSize", 2);
    }
}

public class Verb_LaunchTorpedo : Verb_ShipWeapon {
    private Building_PhotonLauncher Launcher => (Building_PhotonLauncher)caster;

    protected override int ShotsPerBurst => Mathf.Min(Launcher.SalvoSize, Launcher.Magazine.Count);

    public override bool Available() {
        return base.Available() && !Launcher.Magazine.IsEmpty;
    }

    protected override bool TryCastShot() {
        if (currentTarget.HasThing && currentTarget.Thing.Map != caster.Map) {
            // The target died or left, so the rest of the salvo stays in the tubes.
            return false;
        }

        lastShotTick = Find.TickManager.TicksGame;
        Vector3 tube = Launcher.Magazine.NextTubePosition;
        ThingDef shell = Launcher.Magazine.TakeNext();

        Projectile torpedo = (Projectile)GenSpawn.Spawn(shell.projectileWhenLoaded, caster.Position, caster.Map);
        torpedo.Launch(
            caster,
            tube,
            FindImpactCell(),
            currentTarget,
            ProjectileHitFlags.All,
            preventFriendlyFire,
            EquipmentSource);
        FleckMaker.ThrowLightningGlow(tube, caster.Map, 1.5f);
        return true;
    }

    /// Scatters like a mortar, only tighter. The guidance never brings a torpedo down on the ship that fired it.
    private IntVec3 FindImpactCell() {
        float missRadius = VerbUtility.CalculateAdjustedForcedMiss(
            verbProps.ForcedMissRadius,
            currentTarget.Cell - caster.Position);

        return GenRadial
            .RadialCellsAround(currentTarget.Cell, missRadius, useCenter: true)
            .Where(cell => cell.InBounds(caster.Map) && !ShipHull.Contains(caster, cell))
            .RandomElementWithFallback(currentTarget.Cell);
    }

    public override float HighlightFieldRadiusAroundTarget(out bool needLOSToCenter) {
        needLOSToCenter = false;
        ThingDef nextShell = Launcher.Magazine.NextShell;
        if (nextShell == null) {
            return 0f;
        }

        ProjectileProperties projectile = nextShell.projectileWhenLoaded.projectile;
        return projectile.explosionRadius + projectile.explosionRadiusDisplayPadding;
    }
}

public class Projectile_PhotonTorpedo : Projectile_Explosive {
    protected override void Impact(Thing hitThing, bool blockedByShield = false) {
        // Save Our Ship 2 flies a torpedo to the edge of the map to show it leaving for the enemy ship.
        // It has left by then, so it must not go off here.
        if (Position.OnEdge(Map)) {
            Destroy();
            return;
        }

        base.Impact(hitThing, blockedByShield);
    }
}
