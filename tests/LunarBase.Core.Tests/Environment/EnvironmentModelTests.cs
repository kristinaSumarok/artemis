using LunarBase.Core.Engine;
using LunarBase.Core.Environment;
using Xunit;

namespace LunarBase.Core.Tests.Environment;

public class EnvironmentModelTests
{
    /// <summary>Helper: 5x5 flat grid with a +150 m mountain directly North of center (2, 2).</summary>
    private static LunarSurfaceMap CreateNorthMountainMap()
    {
        var elev = new double[5, 5];
        elev[2, 4] = 150.0; // North of (2, 2) -> blocks Sun near Azimuth 90°
        return new LunarSurfaceMap(elev);
    }

    [Fact]
    public void NewEnvironment_StartsAtAzimuthZero_InFullSunOnFlatPlain()
    {
        var env = new EnvironmentModel(CreateNorthMountainMap(), new GridCoord(2, 2));

        Assert.Equal(0.0, env.SunAzimuthDeg);
        Assert.Equal(1.0, env.IlluminationFactor);
        Assert.Equal(EnvironmentModel.MaxSurfaceTempC, env.SurfaceTemperatureC);
        Assert.False(env.IsInShadow);
        Assert.Equal(0.0, env.SurfaceDustFactor);
    }

    [Fact]
    public void Update_HalfLunarMonth_AdvancesSunAzimuthTo180Degrees()
    {
        var env = new EnvironmentModel(CreateNorthMountainMap(), new GridCoord(2, 2));
        env.Update(EnvironmentModel.LunarMonthTicks / 2);

        Assert.Equal(180.0, env.SunAzimuthDeg, precision: 6);
    }

    [Fact]
    public void GetIlluminationAt_WhenBaseTileIsShadowed_MountainPeakVsatStaysSunlit()
    {
        var map = CreateNorthMountainMap();
        var env = new EnvironmentModel(map, new GridCoord(2, 2));

        // Put Sun directly North at 90° (1/4 of a lunar month) -> behind the mountain at (2, 4)
        long tickAt90Deg = EnvironmentModel.LunarMonthTicks / 4;
        env.Update(tickAt90Deg);

        Assert.Equal(0.0, env.IlluminationFactor, precision: 6);
        Assert.True(env.IsInShadow);

        // A VSAT placed up on the mountain peak (2, 4) remains in 100% sunlight
        Assert.Equal(1.0, env.GetIlluminationAt(2, 4), precision: 6);
    }

    [Fact]
    public void Update_DuringPenumbraEntry_LinearlyFadesIlluminationOver60Ticks()
    {
        var map = CreateNorthMountainMap();
        var env = new EnvironmentModel(map, new GridCoord(2, 2));

        double shadowStartDeg = map[2, 2].BlockedArcs[0].StartDeg;
        long shadowStartTick = (long)Math.Round((shadowStartDeg / 360.0) * EnvironmentModel.LunarMonthTicks);

        // 30 ticks (30 min) into the 1-hour penumbra -> I_sun ≈ 0.5
        env.Update(shadowStartTick + 30);
        Assert.InRange(env.IlluminationFactor, 0.45, 0.55);
        Assert.True(env.IsInShadow);
        Assert.True(env.IsNearTerminator);

        // 60 ticks (1 hr) into shadow -> full darkness (0.0)
        env.Update(shadowStartTick + 60);
        Assert.Equal(0.0, env.IlluminationFactor, precision: 6);
    }

    [Fact]
    public void Update_DeepShadow_CoolsSurfaceTowardMinus220C()
    {
        // Place base directly inside the permanent shadow of PSR Crater Alpha (17, 17) on the 25x25 map
        var map = LunarSurfaceMap.CreateShackletonRimMap(seed: 42);
        var env = new EnvironmentModel(map, new GridCoord(17, 17));

        // Starts already at -220 °C in permanent shadow; stays cold across ticks
        for (int i = 0; i < 60; i++)
            env.Update(i);

        Assert.Equal(0.0, env.IlluminationFactor);
        Assert.Equal(EnvironmentModel.MinSurfaceTempC, env.SurfaceTemperatureC, precision: 4);
    }

    [Fact]
    public void Update_WithActiveEva_AccumulatesMoreDustThanAmbient_AndCleanResetsToZero()
    {
        var ambientEnv = new EnvironmentModel(CreateNorthMountainMap(), new GridCoord(2, 2));
        var evaEnv = new EnvironmentModel(CreateNorthMountainMap(), new GridCoord(2, 2));

        for (int i = 0; i < 60; i++)
        {
            ambientEnv.Update(i, activeEvaCount: 0);
            evaEnv.Update(i, activeEvaCount: 1);
        }

        Assert.Equal(0.004, evaEnv.SurfaceDustFactor - ambientEnv.SurfaceDustFactor, precision: 5);

        evaEnv.CleanSurfaceDust();
        Assert.Equal(0.0, evaEnv.SurfaceDustFactor);
    }

    [Fact]
    public void ApplyLanderPlumeSpike_SinteredPadDramaticallyReducesDustPenalty()
    {
        var noPadEnv = new EnvironmentModel();
        var padEnv = new EnvironmentModel();

        noPadEnv.ApplyLanderPlumeSpike(hasSinteredLandingPad: false);
        padEnv.ApplyLanderPlumeSpike(hasSinteredLandingPad: true);

        Assert.Equal(EnvironmentModel.UnprotectedLandingDustSpike, noPadEnv.SurfaceDustFactor, precision: 6);
        Assert.Equal(EnvironmentModel.SinteredPadLandingDustSpike, padEnv.SurfaceDustFactor, precision: 6);
    }

    [Fact]
    public void GetHoursUntilNextShadow_ReturnsPositiveWhenSunlit_AndInfinityOnPeak()
    {
        var map = CreateNorthMountainMap();
        var env = new EnvironmentModel(map, new GridCoord(2, 2));

        double hoursAtBase = env.GetHoursUntilNextShadow(0);
        double hoursAtPeak = env.GetHoursUntilNextShadow(0, new GridCoord(2, 4));

        Assert.True(hoursAtBase > 0.0 && hoursAtBase < EnvironmentModel.LunarMonthHours);
        Assert.True(double.IsInfinity(hoursAtPeak));
    }
}