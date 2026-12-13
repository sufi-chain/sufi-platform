using System;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

public class ChatAgentRoutineScheduleTests
{
    private static readonly DateTime Now = new(2026, 6, 15, 6, 0, 0, DateTimeKind.Utc);

    private static ChatAgentRoutine Routine() =>
        new(Guid.NewGuid(), null, Guid.NewGuid(), null, Guid.NewGuid(), "Summarize the board", "UTC");

    [Fact]
    public void Minutes_below_15_are_rejected()
    {
        var routine = Routine();
        var error = Should.Throw<BusinessException>(() =>
            routine.SetRepeat(ChatAgentRepeatKind.Minutes, 8, 15, 14, Now));
        error.Code.ShouldBe(AIHooshvareErrorCodes.InvalidAgentToolScope);
    }

    [Fact]
    public void Each_repeat_kind_sets_the_next_run()
    {
        var none = Routine();
        none.SetRepeat(ChatAgentRepeatKind.None, 9, 0, null, Now);
        none.NextRunAt.ShouldBe(new DateTime(2026, 6, 15, 9, 0, 0, DateTimeKind.Utc));
        none.MarkRan(none.NextRunAt!.Value);
        none.IsPaused.ShouldBeTrue();
        none.NextRunAt.ShouldBeNull();

        var minutes = Routine();
        minutes.SetRepeat(ChatAgentRepeatKind.Minutes, 8, 15, 15, Now);
        minutes.MarkRan(minutes.NextRunAt!.Value);
        minutes.NextRunAt.ShouldBe(new DateTime(2026, 6, 15, 8, 30, 0, DateTimeKind.Utc));

        var hours = Routine();
        hours.SetRepeat(ChatAgentRepeatKind.Hours, 11, 0, 2, Now);
        hours.MarkRan(hours.NextRunAt!.Value);
        hours.NextRunAt.ShouldBe(new DateTime(2026, 6, 15, 13, 0, 0, DateTimeKind.Utc));

        var daily = Routine();
        daily.SetRepeat(ChatAgentRepeatKind.Daily, 9, 0, null, Now);
        daily.MarkRan(daily.NextRunAt!.Value);
        daily.NextRunAt.ShouldBe(new DateTime(2026, 6, 16, 9, 0, 0, DateTimeKind.Utc));

        var weekly = Routine();
        weekly.SetRepeat(ChatAgentRepeatKind.Weekly, 10, 30, null, Now);
        weekly.MarkRan(weekly.NextRunAt!.Value);
        weekly.NextRunAt.ShouldBe(new DateTime(2026, 6, 22, 10, 30, 0, DateTimeKind.Utc));

        var monthly = Routine();
        monthly.SetRepeat(ChatAgentRepeatKind.Monthly, 12, 0, null, Now);
        monthly.MarkRan(monthly.NextRunAt!.Value);
        monthly.NextRunAt.ShouldBe(new DateTime(2026, 7, 15, 12, 0, 0, DateTimeKind.Utc));

        var yearly = Routine();
        yearly.SetRepeat(ChatAgentRepeatKind.Yearly, 9, 0, null, Now);
        yearly.MarkRan(yearly.NextRunAt!.Value);
        yearly.NextRunAt.ShouldBe(new DateTime(2027, 6, 15, 9, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Legacy_clock_stays_daily_until_a_repeat_is_saved()
    {
        var routine = Routine();
        routine.SetClock(null, 9, 0, Now);
        routine.RepeatKind.ShouldBeNull();
        routine.MarkRan(routine.NextRunAt!.Value);
        routine.NextRunAt.ShouldBe(new DateTime(2026, 6, 16, 9, 0, 0, DateTimeKind.Utc));
        routine.IsPaused.ShouldBeFalse();
    }
}
