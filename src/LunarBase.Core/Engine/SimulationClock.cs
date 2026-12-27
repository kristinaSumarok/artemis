namespace LunarBase.Core.Engine;

/// <summary>
/// Supported simulation speeds in ticks per real second (REQ-SIM-001).
/// Each tick represents exactly 1 simulated minute.
/// </summary>
public enum SimulationSpeed
{
    Paused = 0,
    Normal1x = 1,
    Fast5x = 5,
    Ultra20x = 20
}

/// <summary>
/// Unified mission clock driving all environmental, subsystem, and FDIR updates (REQ-SIM-002).
/// </summary>
public sealed class SimulationClock
{
    public const int MinutesPerTick = 1;
    public const int MinutesPerHour = 60;
    public const int MinutesPerDay = 1440;

    /// <summary>Total simulated ticks (minutes) elapsed since touchdown.</summary>
    public long TotalTicks { get; private set; }

    /// <summary>Current simulation speed multiplier.</summary>
    public SimulationSpeed Speed { get; private set; } = SimulationSpeed.Normal1x;

    public bool IsPaused => Speed == SimulationSpeed.Paused;

    public TimeSpan ElapsedTime => TimeSpan.FromMinutes(TotalTicks * MinutesPerTick);

    /// <summary>Total elapsed days as a floating-point value (useful for physics equations).</summary>
    public double ElapsedDays => (double)TotalTicks / MinutesPerDay;

    /// <summary>Total elapsed hours as a floating-point value.</summary>
    public double ElapsedHours => (double)TotalTicks / MinutesPerHour;

    /// <summary>1-based Mission Elapsed Day (Day 1 starts at tick 0).</summary>
    public int MissionDay => (int)(TotalTicks / MinutesPerDay) + 1;

    public int HourOfDay => (int)((TotalTicks % MinutesPerDay) / MinutesPerHour);

    public int MinuteOfHour => (int)(TotalTicks % MinutesPerHour);

    /// <summary>NASA-style Mission Elapsed Time (MET) string, e.g. "MET 001d 02:15".</summary>
    public string FormattedMet => $"MET {TotalTicks / MinutesPerDay:D3}d {HourOfDay:D2}:{MinuteOfHour:D2}";

    /// <summary>Advances the clock by exactly 1 simulated minute.</summary>
    public void AdvanceTick()
    {
        TotalTicks++;
    }

    public void SetSpeed(SimulationSpeed newSpeed)
    {
        Speed = newSpeed;
    }

    /// <summary>Restores clock state from a saved snapshot.</summary>
    public void Restore(long totalTicks, SimulationSpeed speed)
    {
        if (totalTicks < 0)
            throw new ArgumentOutOfRangeException(nameof(totalTicks), "TotalTicks cannot be negative.");

        TotalTicks = totalTicks;
        Speed = speed;
    }
}