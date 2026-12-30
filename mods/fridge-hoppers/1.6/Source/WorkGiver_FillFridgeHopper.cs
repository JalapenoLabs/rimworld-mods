using RimWorld;
using Verse;

namespace FridgeHoppers;

/// Vanilla's own hopper-filling job, pointed at fridge hoppers.
///
/// Vanilla looks for the hopper by its exact def, so without this, fridge hoppers would only be filled by ordinary
/// hauling, which has a lower priority and does not clear the wrong food out of a hopper.
public class WorkGiver_FillFridgeHopper : WorkGiver_CookFillHopper {
    public override ThingRequest PotentialWorkThingRequest =>
        ThingRequest.ForDef(FridgeHopperDefOf.NebFridgeHopper);
}
