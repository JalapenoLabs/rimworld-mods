using RimWorld;
using UnityEngine;
using Verse;

namespace FridgeHoppers;

public class CompProperties_HopperFridge : CompProperties {
    /// In Celsius. Food stops spoiling below 0.
    public float temperature = -10f;

    public CompProperties_HopperFridge() {
        compClass = typeof(CompHopperFridge);
    }
}

/// Keeps the food in a hopper cold while the hopper has power, and draws no power while the hopper is empty.
public class CompHopperFridge : ThingComp {
    CompPowerTrader power;

    CompProperties_HopperFridge Props => (CompProperties_HopperFridge) props;

    public override void PostSpawnSetup(bool respawningAfterLoad) {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
    }

    public override void CompTickRare() {
        base.CompTickRare();

        bool isEmpty = parent.Position.GetFirstItem(parent.Map) == null;
        float watts = isEmpty
            ? power.Props.idlePowerDraw
            : power.Props.PowerConsumption;
        power.PowerOutput = -watts;
    }

    public float TemperatureInside(float roomTemperature) {
        if (!power.PowerOn) {
            return roomTemperature;
        }

        // A walk-in freezer can be colder than the fridge, and the fridge should not warm its food up.
        return Mathf.Min(roomTemperature, Props.temperature);
    }

    public override string CompInspectStringExtra() {
        // Other mods can make hoppers movable, and a packed-up hopper has no room around it and no power.
        if (!parent.Spawned) {
            return null;
        }

        // "Temperature" is a vanilla string, so this line is already translated into every language.
        float temperature = TemperatureInside(parent.AmbientTemperature);
        return "Temperature".Translate() + ": " + temperature.ToStringTemperature("F0");
    }
}
