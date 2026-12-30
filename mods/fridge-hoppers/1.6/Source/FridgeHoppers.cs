/*************************************************************************
 * Neb's Fridge Hoppers, a RimWorld mod by JalapenoLabs.
 *
 * Adds a powered hopper that keeps the food inside it frozen. It inherits
 * everything else from the vanilla hopper, see 1.6/Patches/Hopper.xml.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace FridgeHoppers;

[StaticConstructorOnStartup]
public static class FridgeHoppersStartup {
    static FridgeHoppersStartup() {
        new Harmony("jalapenolabs.rimworld.fridgehoppers").PatchAll();
        AddBuildButtonToMachines();
    }

    /// Gives every machine that takes hoppers, from any mod, a button to build a fridge hopper when selected.
    ///
    /// This is code and not an XML patch because paste mods patch the same list, and some of them behave differently
    /// when it already exists. Here every mod's XML is already loaded, so none of them can notice.
    static void AddBuildButtonToMachines() {
        foreach (ThingDef machine in DefDatabase<ThingDef>.AllDefs) {
            if (machine.building is not { wantsHopperAdjacent: true }) {
                continue;
            }

            machine.building.relatedBuildCommands ??= new List<ThingDef>();
            machine.building.relatedBuildCommands.Add(FridgeHopperDefOf.NebFridgeHopper);
        }
    }
}

[DefOf]
public static class FridgeHopperDefOf {
    public static ThingDef NebFridgeHopper;

    static FridgeHopperDefOf() {
        DefOfHelper.EnsureInitializedInCtor(typeof(FridgeHopperDefOf));
    }
}

/// Makes food in a fridge hopper feel the cold.
///
/// Paste machines look for food lying on the hopper's cell, so the food has to stay out on the map, where the game
/// gives it the temperature of the room. Spoilage and the "frozen" label both read this property.
[HarmonyPatch(typeof(Thing), nameof(Thing.AmbientTemperature), MethodType.Getter)]
public static class Thing_AmbientTemperature_Patch {
    public static void Postfix(Thing __instance, ref float __result) {
        // The hopper itself and pawns climbing over it stay at room temperature.
        if (__instance.def.category != ThingCategory.Item || !__instance.Spawned) {
            return;
        }

        Building building = __instance.Position.GetEdifice(__instance.Map);
        CompHopperFridge fridge = building?.GetComp<CompHopperFridge>();
        if (fridge != null) {
            __result = fridge.TemperatureInside(__result);
        }
    }
}
