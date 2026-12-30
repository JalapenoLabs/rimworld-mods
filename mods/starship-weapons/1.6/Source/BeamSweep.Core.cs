/*************************************************************************
 * Neb's Starship Weapons — the path a phaser beam sweeps.
 *
 * Plain maths with no game types, so the tests can run it without RimWorld.
 *
 * Creative Commons License Attribution-ShareAlike 4.0 International
 *************************************************************************/

using System;
using System.Collections.Generic;

namespace StarshipWeapons;

internal static class BeamSweep {
    /// The game stops counting distance against a shooter's accuracy at this many cells. The same limit applies here,
    /// or nobody could hit anything across a whole map.
    private const float MaxAccuracyDistance = 45f;

    /// Points the beam passes through, as offsets from the target. They run across the line of fire in a shallow arc
    /// like the Tesseron's. The middle of the arc crosses the target itself, and both ends curve away from the ship.
    public static List<(float X, float Z)> Plan(
        float towardX,
        float towardZ,
        float width,
        float curvature,
        int pointCount,
        bool isReversed
    ) {
        float length = (float)Math.Sqrt(towardX * towardX + towardZ * towardZ);
        float forwardX = towardX / length;
        float forwardZ = towardZ / length;

        List<(float X, float Z)> points = new List<(float X, float Z)>(pointCount);
        for (int index = 0; index < pointCount; index++) {
            float progress = index / (float)(pointCount - 1);
            float across = (progress - 0.5f) * (isReversed ? -width : width);
            float away = curvature * (1f - (float)Math.Sin(progress * Math.PI));

            points.Add((
                forwardZ * across + forwardX * away,
                -forwardX * across + forwardZ * away));
        }
        return points;
    }

    /// How far off target the middle of a sweep can land. A steady gunner keeps it close, and distance opens it up.
    public static float DriftRadius(float accuracyPerCell, float distance, float maxDrift) {
        double hitChance = Math.Pow(accuracyPerCell, Math.Min(distance, MaxAccuracyDistance));
        return maxDrift * (1f - (float)hitChance);
    }
}
