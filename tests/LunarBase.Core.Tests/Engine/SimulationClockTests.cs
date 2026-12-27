using LunarBase.Core.Engine;
using Xunit;

namespace LunarBase.Core.Tests.Engine;

public class SimulationClockTests
{
    [Fact]
    public void NewClock_StartsAtTouchdown_MetZero()
    {
        var clock = new SimulationClock();

        Assert.Equal(0, clock.TotalTicks);
        Assert.Equal(1, clock.MissionDay);
        Assert.Equal(SimulationSpeed.Normal1x, clock.Speed);
        Assert.False(clock.IsPaused);
        Assert.Equal("MET 000d 00:00", clock.FormattedMet);
    }

    [Fact]
    public void AdvanceTick_IncrementsByOneSimulatedMinute()
    {
        var clock = new SimulationClock();

        for (int i = 0; i < 135; i++) // 2 hours, 15 minutes
            clock.AdvanceTick();

        Assert.Equal(135, clock.TotalTicks);
        Assert.Equal(2.25, clock.ElapsedHours, precision: 6);
        Assert.Equal("MET 000d 02:15", clock.FormattedMet);
    }

    [Fact]
    public void AdvanceTick_FullDay_RollsOverToMissionDay2()
    {
        var clock = new SimulationClock();

        for (int i = 0; i < SimulationClock.MinutesPerDay; i++)
            clock.AdvanceTick();

        Assert.Equal(1.0, clock.ElapsedDays, precision: 6);
        Assert.Equal(2, clock.MissionDay);
        Assert.Equal("MET 001d 00:00", clock.FormattedMet);
    }

    [Fact]
    public void SetSpeed_Paused_SetsIsPausedTrue()
    {
        var clock = new SimulationClock();

        clock.SetSpeed(SimulationSpeed.Paused);

        Assert.True(clock.IsPaused);
        Assert.Equal(0, (int)clock.Speed);
    }

    [Fact]
    public void Restore_NegativeTicks_ThrowsArgumentOutOfRangeException()
    {
        var clock = new SimulationClock();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            clock.Restore(-1, SimulationSpeed.Normal1x));
    }
}