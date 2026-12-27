using LunarBase.Core.Environment;
using Xunit;

namespace LunarBase.Core.Tests.Environment;

public class LunarSurfaceMapTests
{
    [Fact]
    public void CreateShackletonRimMap_Is5KmBy5Km_WithFlatLandingSite_HighPeak_AndPsrCraters()
    {
        var map = LunarSurfaceMap.CreateShackletonRimMap(seed: 42);

        Assert.Equal(25, map.Width);
        Assert.Equal(25, map.Height);
        Assert.Equal(5000.0, map.WidthMeters);
        Assert.Equal(5000.0, map.HeightMeters);

        // Primary landing tile (6, 6) is flat, pre-verified, and safe to land on
        var landingTile = map.GetTile(map.DefaultBaseCoord);
        Assert.Equal(new GridCoord(6, 6), landingTile.Coord);
        Assert.True(landingTile.IsGroundTruthVerified);
        Assert.True(landingTile.CanLandHere);
        Assert.True(landingTile.CanDeployHabitat);

        // Connecting Ridge peak at (18, 5) has >95% sunlight
        var peakTile = map[18, 5];
        Assert.True(peakTile.SunlitFraction > 0.95, $"Expected sunlit peak > 95%, got {peakTile.SunlitFraction:P1}");

        // PSR Crater Alpha at (17, 17) is permanently shadowed with High hydrogen hint
        var psrTile = map[17, 17];
        Assert.Equal(0.0, psrTile.SunlitFraction);
        Assert.Equal(OrbitalHydrogenHint.High, psrTile.HydrogenHint);
    }

    [Fact]
    public void LoadFromJson_WithPrecomputedLolaShadowMasks_PreservesExactShadowsAndMetadata()
    {
        var dataset = new LunarMapDataset
        {
            Name = "LOLA Shackleton Connecting Ridge Slice",
            Source = "NASA LRO LOLA 200m",
            Width = 2,
            Height = 2,
            TileSizeMeters = 200.0,
            DefaultBaseCoord = new GridCoord(0, 0),
            Elevations =
            [
                [10.0, 12.0],  // y = 0
                [11.0, -80.0]  // y = 1
            ],
            // Simulate a distant 30 km mountain outside the 2x2 slice blocking 200°–260°
            PrecomputedBlockedArcs =
            [
                [[new BlockedArcDto(200.0, 260.0)], []],
                [[], [new BlockedArcDto(0.0, 360.0)]]
            ],
            HydrogenHints =
            [
                [OrbitalHydrogenHint.None, OrbitalHydrogenHint.None],
                [OrbitalHydrogenHint.Low, OrbitalHydrogenHint.High]
            ],
            ActualIceWeightPercent =
            [
                [0.0, 0.0],
                [0.5, 6.4]
            ]
        };

        string json = dataset.ToJson();
        var map = LunarSurfaceMap.LoadFromJson(json);

        Assert.Equal("NASA LRO LOLA 200m", map.Source);
        Assert.True(map[0, 0].IsGroundTruthVerified);

        // Distant pre-baked 60° shadow arc preserved on (0, 0) even though local elevation is flat
        var baseArc = Assert.Single(map[0, 0].BlockedArcs);
        Assert.Equal(200.0, baseArc.StartDeg);
        Assert.Equal(260.0, baseArc.EndDeg);

        // PSR tile (1, 1) stays hidden until scouted, then reveals 6.4% wt ice
        Assert.Equal(0.0, map[1, 1].SunlitFraction);
        Assert.Null(map[1, 1].ConfirmedIceWeightPercent);
        map[1, 1].VerifyGroundTruth();
        Assert.Equal(6.4, map[1, 1].ConfirmedIceWeightPercent);
        Assert.True(map[1, 1].IsViableIceDeposit);
    }

    [Fact]
    public void MountainToTheEast_BlocksSunlightNearAzimuthZero_ButNotWest()
    {
        var elev = new double[5, 5];
        elev[4, 2] = 100.0;

        var map = new LunarSurfaceMap(elev);
        var center = map[2, 2];
        var peak = map[4, 2];

        Assert.Contains(center.BlockedArcs, arc => arc.StartDeg <= 0.0 || arc.EndDeg >= 360.0);
        Assert.True(center.SunlitFraction > 0.85 && center.SunlitFraction < 1.0);
        Assert.Empty(peak.BlockedArcs);
        Assert.Equal(1.0, peak.SunlitFraction);
    }

    [Fact]
    public void SteepCraterWall_ExceedsRoverSlopeLimit_AndRequiresHopper()
    {
        var elev = new double[3, 3];
        elev[2, 1] = -200.0;

        var map = new LunarSurfaceMap(elev);
        var rimTile = map[1, 1];

        Assert.True(rimTile.SlopeDeg > SurfaceTile.MaxRoverSlopeDeg);
        Assert.True(rimTile.RequiresHopperForRecon);
        Assert.False(rimTile.CanLandHere);
        Assert.False(rimTile.CanDeployHabitat);
    }

    [Fact]
    public void OrbitalFalsePositiveTile_HasHighHint_ButIsNotViableIceAfterScouting()
    {
        var map = LunarSurfaceMap.CreateShackletonRimMap(seed: 42);
        var falsePositive = map[4, 17];

        Assert.Equal(OrbitalHydrogenHint.High, falsePositive.HydrogenHint);
        falsePositive.VerifyGroundTruth();

        Assert.Equal(0.4, falsePositive.ConfirmedIceWeightPercent);
        Assert.False(falsePositive.IsViableIceDeposit);
    }

    [Fact]
    public void GetDistanceMeters_ComputesEuclideanDistanceAcrossGrid()
    {
        var map = LunarSurfaceMap.CreateShackletonRimMap();
        double dist = map.GetDistanceMeters(new GridCoord(1, 1), new GridCoord(4, 5));

        Assert.Equal(1000.0, dist, precision: 6);
    }
}