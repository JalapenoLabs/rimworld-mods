/*************************************************************************
 * Neb's Starship Weapons — Hard Burn support.
 *
 * Hard Burn fights ships kilometres apart, off the map, and works out every shot
 * itself. Any building with its weapon component joins in, and Patches/HardBurn.xml
 * adds that component to ours. What it cannot know is that a phaser needs someone
 * at the controls, or what is in our launcher's tubes. These patches tell it.
 *
 * Hard Burn is optional, so everything here goes through reflection.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace StarshipWeapons;

[StaticConstructorOnStartup]
internal static class HardBurnCompat {
    private const string PackageId = "cjessop.hardburnoverhaul";

    /// Whether a crew member is at a gun's battle station: (pawn, gun).
    private static readonly Func<Pawn, Thing, bool> IsGunnerOnPost;

    /// The Hard Burn projectile for a kind of ammunition: weapon.ProjectileFor(ammunition).
    private static readonly MethodInfo ProjectileFor;

    /// The name of the projectile a weapon fires next, on Hard Burn's own record of the weapon.
    private static readonly FieldInfo MountKey;

    static HardBurnCompat() {
        if (ModLister.GetActiveModWithIdentifier(PackageId, ignorePostfix: true) == null) {
            return;
        }

        try {
            Type weapon = AccessTools.TypeByName("HardBurn.CompHBShipWeapon");
            MethodInfo gunnerOnPost = AccessTools.Method("HardBurn.CrewPosts:GunnerOnPost");
            IsGunnerOnPost = AccessTools.MethodDelegate<Func<Pawn, Thing, bool>>(gunnerOnPost);
            ProjectileFor = AccessTools.Method(weapon, "ProjectileFor");
            MountKey = AccessTools.Field("HardBurn.Core.Tactical.WeaponMount:Key");

            Harmony harmony = new Harmony("jalapenolabs.rimworld.starshipweapons");
            harmony.Patch(AccessTools.Method(weapon, "Ready"), postfix: Postfix(nameof(AfterReady)));
            harmony.Patch(AccessTools.PropertyGetter(weapon, "Rounds"), postfix: Postfix(nameof(AfterRounds)));
            harmony.Patch(AccessTools.Method(weapon, "SyncTo"), postfix: Postfix(nameof(AfterSyncTo)));
            harmony.Patch(AccessTools.Method(weapon, "ConsumeRounds"), postfix: Postfix(nameof(AfterConsumeRounds)));
            harmony.Patch(
                AccessTools.Method(weapon, "CompInspectStringExtra"),
                postfix: Postfix(nameof(AfterInspectString)));
        } catch (Exception error) {
            Log.Error(
                "[Starship Weapons] This version of Hard Burn is not supported, so the weapons may not work in its "
                + $"ship battles. They still work on the map. {error}");
        }
    }

    private static HarmonyMethod Postfix(string name) {
        return new HarmonyMethod(typeof(HardBurnCompat), name);
    }

    /// What a shell does in a ship battle. Without a shell, it is what the launcher falls back to: a mortar shell.
    private static Def FindProjectile(ThingComp weapon, ThingDef shell) {
        return (Def)ProjectileFor.Invoke(weapon, new object[] { shell });
    }

    /// Hard Burn translates the reason itself.
    private static void AfterReady(ThingComp __instance, ref bool __result, ref string reason) {
        if (__result && __instance.parent is Building_PhaserArray phaser && !IsCrewed(phaser)) {
            __result = false;
            reason = "StarshipWeapons.NoGunner";
        }
    }

    private static bool IsCrewed(Building_PhaserArray phaser) {
        return phaser.GetComp<CompMannable>().MannedNow
            || phaser.Map.mapPawns.FreeColonistsSpawned.Any(pawn => IsGunnerOnPost(pawn, phaser));
    }

    private static void AfterRounds(ThingComp __instance, ref int __result) {
        if (__instance.parent is Building_PhotonLauncher { Magazine: not null } launcher) {
            __result = launcher.Magazine.Count;
        }
    }

    private static void AfterSyncTo(ThingComp __instance, object __0) {
        if (__instance.parent is Building_PhotonLauncher { Magazine.NextShell: not null } launcher) {
            MountKey.SetValue(__0, FindProjectile(__instance, launcher.Magazine.NextShell).defName);
        }
    }

    /// Hard Burn names the fallback projectile here whatever is loaded, so this swaps in the round that fires next.
    private static void AfterInspectString(ThingComp __instance, ref string __result) {
        if (__instance.parent is not Building_PhotonLauncher { Magazine: not null } launcher) {
            return;
        }

        string nextRound = launcher.Magazine.IsEmpty
            ? ""
            : $": {FindProjectile(__instance, launcher.Magazine.NextShell).LabelCap}";
        __result = __result.Replace($": {FindProjectile(__instance, null).LabelCap}", nextRound);
    }

    private static void AfterConsumeRounds(ThingComp __instance, int __0) {
        if (__instance.parent is not Building_PhotonLauncher launcher) {
            return;
        }

        for (int fired = 0; fired < __0 && !launcher.Magazine.IsEmpty; fired++) {
            launcher.Magazine.TakeNext();
        }
    }
}
