using StarshipWeapons;

namespace StarshipWeapons.Tests;

public class BeamSweepTests {
    // The values in ShipWeapons.xml.
    private const float Width = 5f;
    private const float Curvature = 0.6f;
    private const int PointCount = 12;

    public static TheoryData<float, float> Directions => new() {
        { 60f, 0f },
        { -60f, 0f },
        { 0f, 60f },
        { 0f, -60f },
        { 70f, 20f },
        { -35f, 90f },
    };

    // A target that stands still used to be missed, because the whole arc sat 0.6 cells in front of it.
    [Theory]
    [MemberData(nameof(Directions))]
    public void The_middle_of_the_sweep_crosses_the_target(float towardX, float towardZ) {
        List<(float X, float Z)> sweep = Plan(towardX, towardZ);

        double closest = sweep.Min(point => Math.Sqrt(point.X * point.X + point.Z * point.Z));

        Assert.True(closest < 0.25, $"The beam came no closer than {closest:F2} cells.");
    }

    [Theory]
    [MemberData(nameof(Directions))]
    public void It_runs_the_full_width_across_the_line_of_fire(float towardX, float towardZ) {
        List<(float X, float Z)> sweep = Plan(towardX, towardZ);

        Assert.Equal(PointCount, sweep.Count);
        Assert.Equal(-Width / 2f, Across(sweep[0], towardX, towardZ), 3);
        Assert.Equal(Width / 2f, Across(sweep[^1], towardX, towardZ), 3);
    }

    [Theory]
    [MemberData(nameof(Directions))]
    public void Both_ends_curve_away_from_the_ship(float towardX, float towardZ) {
        List<(float X, float Z)> sweep = Plan(towardX, towardZ);

        Assert.Equal(Curvature, Away(sweep[0], towardX, towardZ), 3);
        Assert.Equal(Curvature, Away(sweep[^1], towardX, towardZ), 3);
    }

    [Fact]
    public void A_reversed_sweep_is_the_same_path_the_other_way() {
        List<(float X, float Z)> forward = Plan(60f, 20f);
        List<(float X, float Z)> reversed = BeamSweep.Plan(60f, 20f, Width, Curvature, PointCount, isReversed: true);

        for (int index = 0; index < PointCount; index++) {
            Assert.Equal(forward[index].X, reversed[PointCount - 1 - index].X, 3);
            Assert.Equal(forward[index].Z, reversed[PointCount - 1 - index].Z, 3);
        }
    }

    [Fact]
    public void A_better_gunner_drifts_less() {
        float novice = BeamSweep.DriftRadius(accuracyPerCell: 0.93f, distance: 40f, maxDrift: 4f);
        float expert = BeamSweep.DriftRadius(accuracyPerCell: 0.99f, distance: 40f, maxDrift: 4f);

        Assert.True(expert < novice / 2f);
        Assert.Equal(0f, BeamSweep.DriftRadius(accuracyPerCell: 1f, distance: 40f, maxDrift: 4f));
    }

    [Fact]
    public void Drift_grows_with_distance_up_to_the_games_accuracy_limit() {
        float near = BeamSweep.DriftRadius(accuracyPerCell: 0.97f, distance: 30f, maxDrift: 4f);
        float far = BeamSweep.DriftRadius(accuracyPerCell: 0.97f, distance: 45f, maxDrift: 4f);
        float acrossTheMap = BeamSweep.DriftRadius(accuracyPerCell: 0.97f, distance: 250f, maxDrift: 4f);

        Assert.True(near < far);
        Assert.Equal(far, acrossTheMap);
        Assert.True(acrossTheMap <= 4f);
    }

    private static List<(float X, float Z)> Plan(float towardX, float towardZ) {
        return BeamSweep.Plan(towardX, towardZ, Width, Curvature, PointCount, isReversed: false);
    }

    private static double Across((float X, float Z) point, float towardX, float towardZ) {
        double length = Math.Sqrt(towardX * towardX + towardZ * towardZ);
        return (point.X * towardZ - point.Z * towardX) / length;
    }

    private static double Away((float X, float Z) point, float towardX, float towardZ) {
        double length = Math.Sqrt(towardX * towardX + towardZ * towardZ);
        return (point.X * towardX + point.Z * towardZ) / length;
    }
}
