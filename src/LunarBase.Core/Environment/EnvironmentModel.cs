using LunarBase.Core.Engine;

namespace LunarBase.Core.Environment;

/// <summary>
/// Models Lunar South Pole sun azimuth, heightmap-driven terrain shadows,
/// external surface temperature (LRO Diviner curve), and regolith dust accumulation
/// (REQ-PWR-001, REQ-FDIR-007, REQ-FDIR-008).
/// </summary>
public sealed class EnvironmentModel
{
    // Lunar synodic month ≈ 29.5 Earth days (708 hours = 42,480 one-minute ticks)
    public const double LunarMonthHours = 708.0;
    public const long LunarMonthTicks = 708 * SimulationClock.MinutesPerHour;

    // Angular speed of the Sun circling the South Pole horizon (~0.5085° per simulated hour)
    public const double DegreesPerHour = 360.0 / LunarMonthHours;
    public const double HoursPerDegree = LunarMonthHours / 360.0;

    // 1-hour penumbra fade (~0.5085° arc) and ±4-hour thermal moonquake terminator window
    public const double PenumbraWidthDeg = 1.0 * DegreesPerHour;
    public const double TerminatorWindowDeg = 4.0 * DegreesPerHour;

    // LRO Diviner calibrated South Pole surface temperature bounds (°C)
    public const double MinSurfaceTempC = -220.0;
    public const double MaxSurfaceTempC = 50.0;
    public const double ThermalLagAlpha = 0.015;

    // Regolith dust parameters (04-simulation-logic.md §2.3)
    public const double MaxDustFactor = 0.60;
    public const double AmbientDustPerDay = 0.0005;
    public const double EvaDustPerHour = 0.004;
    public const double UnprotectedLandingDustSpike = 0.15;
    public const double SinteredPadLandingDustSpike = 0.01;

    /// <summary>Underlying heightmap grid of the Lunar South Pole operations sector.</summary>
    public LunarSurfaceMap SurfaceMap { get; }

    /// <summary>Grid coordinate of the primary touchdown / habitat site.</summary>
    public GridCoord BaseCoord { get; }

    /// <summary>Tile where the main habitat/lander is located.</summary>
    public SurfaceTile BaseTile => SurfaceMap.GetTile(BaseCoord);

    /// <summary>Current compass angle of the Sun along the South Pole horizon [0, 360).</summary>
    public double SunAzimuthDeg { get; private set; } = 0.0;

    /// <summary>Current solar illumination factor I_sun in [0.0, 1.0] at BaseCoord.</summary>
    public double IlluminationFactor { get; private set; }

    /// <summary>Current external lunar surface temperature T_ext (°C) at BaseCoord.</summary>
    public double SurfaceTemperatureC { get; private set; }

    /// <summary>True when BaseCoord is inside a terrain shadow (I_sun &lt; 1.0).</summary>
    public bool IsInShadow => IlluminationFactor < 1.0;

    /// <summary>True within ±4 hours of entering or exiting a shadow at BaseCoord (thermal moonquake window).</summary>
    public bool IsNearTerminator { get; private set; }

    /// <summary>Cumulative dust degradation factor D_dust in [0.0, 0.60] for exposed surface assets.</summary>
    public double SurfaceDustFactor { get; private set; } = 0.0;

    public EnvironmentModel(LunarSurfaceMap? surfaceMap = null, GridCoord? baseCoord = null)
    {
        SurfaceMap = surfaceMap ?? LunarSurfaceMap.CreateShackletonRimMap();
        BaseCoord = baseCoord ?? SurfaceMap.DefaultBaseCoord;

        if (!SurfaceMap.IsInBounds(BaseCoord))
            throw new ArgumentOutOfRangeException(nameof(baseCoord), "BaseCoord must be inside SurfaceMap bounds.");

        IlluminationFactor = ComputeIllumination(SunAzimuthDeg, BaseTile.BlockedArcs);
        SurfaceTemperatureC = MinSurfaceTempC + ((MaxSurfaceTempC - MinSurfaceTempC) * IlluminationFactor);
    }

    /// <summary>Advances the lunar environment by one 1-minute tick.</summary>
    public void Update(long totalTicks, int activeEvaCount = 0)
    {
        if (totalTicks < 0)
            throw new ArgumentOutOfRangeException(nameof(totalTicks));
        if (activeEvaCount < 0)
            throw new ArgumentOutOfRangeException(nameof(activeEvaCount));

        // 1. Advance Sun compass position along the horizon
        SunAzimuthDeg = ComputeSunAzimuthDeg(totalTicks);

        // 2. Compute illumination & terminator state at the main habitat tile
        IlluminationFactor = ComputeIllumination(SunAzimuthDeg, BaseTile.BlockedArcs);
        IsNearTerminator = ComputeIsNearTerminator(SunAzimuthDeg, BaseTile.BlockedArcs);

        // 3. External surface temperature (LRO Diviner thermal lag model)
        double targetTempC = MinSurfaceTempC + ((MaxSurfaceTempC - MinSurfaceTempC) * IlluminationFactor);
        SurfaceTemperatureC += ThermalLagAlpha * (targetTempC - SurfaceTemperatureC);

        // 4. Regolith dust accumulation
        double ambientDelta = AmbientDustPerDay / SimulationClock.MinutesPerDay;
        double evaDelta = (EvaDustPerHour / SimulationClock.MinutesPerHour) * activeEvaCount;
        SurfaceDustFactor = Math.Clamp(SurfaceDustFactor + ambientDelta + evaDelta, 0.0, MaxDustFactor);
    }

    /// <summary>Returns current solar illumination I_sun [0.0, 1.0] at any map tile (e.g., a remote VSAT mast).</summary>
    public double GetIlluminationAt(GridCoord coord) =>
        ComputeIllumination(SunAzimuthDeg, SurfaceMap.GetTile(coord).BlockedArcs);

    public double GetIlluminationAt(int x, int y) => GetIlluminationAt(new GridCoord(x, y));

    /// <summary>Applies dust ejecta from an arriving cargo or crew lander (REQ-FDIR-008).</summary>
    public void ApplyLanderPlumeSpike(bool hasSinteredLandingPad)
    {
        double spike = hasSinteredLandingPad
            ? SinteredPadLandingDustSpike
            : UnprotectedLandingDustSpike;

        SurfaceDustFactor = Math.Clamp(SurfaceDustFactor + spike, 0.0, MaxDustFactor);
    }

    /// <summary>Resets surface dust factor after completing a cleaning/maintenance task (REQ-FDIR-007).</summary>
    public void CleanSurfaceDust()
    {
        SurfaceDustFactor = 0.0;
    }

    /// <summary>
    /// Returns hours until the next terrain shadow begins for the given tile (defaults to BaseCoord).
    /// Returns 0.0 if currently in shadow, or PositiveInfinity if never shadowed.
    /// </summary>
    public double GetHoursUntilNextShadow(long totalTicks, GridCoord? coord = null)
    {
        var arcs = SurfaceMap.GetTile(coord ?? BaseCoord).BlockedArcs;
        if (arcs.Count == 0)
            return double.PositiveInfinity;

        double azimuth = ComputeSunAzimuthDeg(totalTicks);
        if (ComputeIllumination(azimuth, arcs) < 1.0)
            return 0.0;

        double minDeltaDeg = double.MaxValue;
        foreach (var arc in arcs)
        {
            double deltaDeg = arc.StartDeg >= azimuth
                ? arc.StartDeg - azimuth
                : (360.0 - azimuth) + arc.StartDeg;

            if (deltaDeg < minDeltaDeg)
                minDeltaDeg = deltaDeg;
        }

        return minDeltaDeg * HoursPerDegree;
    }

    public static double ComputeSunAzimuthDeg(long totalTicks)
    {
        long tickInMonth = totalTicks % LunarMonthTicks;
        return ((double)tickInMonth / LunarMonthTicks) * 360.0;
    }

    private static double ComputeIllumination(double azimuthDeg, IReadOnlyList<BlockedAzimuthArc> arcs)
    {
        if (arcs.Count == 0)
            return 1.0;

        bool wrapsAcrossZero = arcs.Any(a => a.StartDeg <= 0.0) && arcs.Any(a => a.EndDeg >= 360.0);

        foreach (var arc in arcs)
        {
            if (arc.IsFullShadow)
                return 0.0;

            if (azimuthDeg < arc.StartDeg || azimuthDeg >= arc.EndDeg)
                continue;

            bool hasEntryPenumbra = !(wrapsAcrossZero && arc.StartDeg <= 0.0);
            bool hasExitPenumbra = !(wrapsAcrossZero && arc.EndDeg >= 360.0);

            if (hasEntryPenumbra && azimuthDeg < arc.StartDeg + PenumbraWidthDeg)
            {
                double progress = (azimuthDeg - arc.StartDeg) / PenumbraWidthDeg;
                return Math.Clamp(1.0 - progress, 0.0, 1.0);
            }

            if (hasExitPenumbra && azimuthDeg >= arc.EndDeg - PenumbraWidthDeg)
            {
                double progress = (azimuthDeg - (arc.EndDeg - PenumbraWidthDeg)) / PenumbraWidthDeg;
                return Math.Clamp(progress, 0.0, 1.0);
            }

            return 0.0;
        }

        return 1.0;
    }

    private static bool ComputeIsNearTerminator(double azimuthDeg, IReadOnlyList<BlockedAzimuthArc> arcs)
    {
        bool wrapsAcrossZero = arcs.Any(a => a.StartDeg <= 0.0) && arcs.Any(a => a.EndDeg >= 360.0);

        foreach (var arc in arcs)
        {
            if (arc.IsFullShadow)
                continue;

            if (!(wrapsAcrossZero && arc.StartDeg <= 0.0) &&
                CircularAngleDistance(azimuthDeg, arc.StartDeg) <= TerminatorWindowDeg)
                return true;

            if (!(wrapsAcrossZero && arc.EndDeg >= 360.0) &&
                CircularAngleDistance(azimuthDeg, arc.EndDeg) <= TerminatorWindowDeg)
                return true;
        }

        return false;
    }

    private static double CircularAngleDistance(double a, double b)
    {
        double diff = Math.Abs(a - b) % 360.0;
        return Math.Min(diff, 360.0 - diff);
    }
}