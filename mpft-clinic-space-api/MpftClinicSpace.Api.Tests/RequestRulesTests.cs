using MpftClinicSpace.Api.Services;

namespace MpftClinicSpace.Api.Tests;

// Pure rules: no database needed.
public class RequestRulesTests
{
    // 1 December 2026, 12:00 UTC (UK is on GMT in winter, so also 12:00 UK time).
    private static readonly DateTime WinterNow = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Validate_StartInThePast_GivesStartError()
    {
        var errors = RequestService.Validate(new DateTime(2026, 12, 1, 11, 0, 0), new DateTime(2026, 12, 1, 13, 0, 0), WinterNow);

        Assert.Contains("Start", errors.Keys);
        Assert.DoesNotContain("End", errors.Keys);
    }

    [Theory]
    [InlineData(0)]   // end equal to start
    [InlineData(-60)] // end an hour before start
    public void Validate_EndNotAfterStart_GivesEndError(int minutesAfterStart)
    {
        var start = new DateTime(2026, 12, 2, 10, 0, 0);

        var errors = RequestService.Validate(start, start.AddMinutes(minutesAfterStart), WinterNow);

        Assert.Contains("End", errors.Keys);
        Assert.DoesNotContain("Start", errors.Keys);
    }

    [Fact]
    public void Validate_FutureStartWithLaterEnd_HasNoErrors()
    {
        var start = new DateTime(2026, 12, 2, 10, 0, 0);

        Assert.Empty(RequestService.Validate(start, start.AddHours(2), WinterNow));
    }

    [Theory]
    [InlineData(10, 45, true)]  // 10:45 UK summer time is 09:45 UTC: before "now" (10:30 UTC), so in the past
    [InlineData(11, 45, false)] // 11:45 UK summer time is 10:45 UTC: after "now", so fine
    public void Validate_StartIsJudgedInUkSummerTime(int hour, int minute, bool expectStartError)
    {
        // 1 July 2026, 10:30 UTC is 11:30 UK time (British Summer Time, UTC+1).
        var summerNow = new DateTime(2026, 7, 1, 10, 30, 0, DateTimeKind.Utc);
        var start = new DateTime(2026, 7, 1, hour, minute, 0);

        var errors = RequestService.Validate(start, start.AddHours(1), summerNow);

        Assert.Equal(expectStartError, errors.ContainsKey("Start"));
    }

    // In 2027 the UK clocks go forward on Sunday 28 March: 01:00 becomes 02:00, so 01:30 never happens.
    private static readonly DateTime LongBefore = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Validate_AStartThatNeverHappens_GivesAClearErrorInsteadOfCrashing()
    {
        var errors = RequestService.Validate(new DateTime(2027, 3, 28, 1, 30, 0), new DateTime(2027, 3, 28, 3, 0, 0), LongBefore);

        Assert.Contains("does not exist", errors["Start"]);
        Assert.DoesNotContain("End", errors.Keys);
    }

    [Fact]
    public void Validate_AnEndThatNeverHappens_GivesAClearErrorInsteadOfCrashing()
    {
        var errors = RequestService.Validate(new DateTime(2027, 3, 28, 0, 30, 0), new DateTime(2027, 3, 28, 1, 30, 0), LongBefore);

        Assert.Contains("does not exist", errors["End"]);
        Assert.DoesNotContain("Start", errors.Keys);
    }

    [Theory]
    [InlineData(0, 59)] // the last minute before the clocks go forward
    [InlineData(2, 0)]  // the first minute after
    public void Validate_TimesJustOutsideTheSkippedHour_AreFine(int hour, int minute)
    {
        var start = new DateTime(2027, 3, 28, hour, minute, 0);

        // Three hours long, so the end is also clear of the skipped hour (00:59 + 1 hour would be 01:59).
        Assert.Empty(RequestService.Validate(start, start.AddHours(3), LongBefore));
    }

    [Fact]
    public void Validate_ATimeThatHappensTwiceInAutumn_IsAllowed()
    {
        // 25 October 2026: the clocks go back, so 01:30 happens twice.
        var start = new DateTime(2026, 10, 25, 1, 30, 0);

        Assert.Empty(RequestService.Validate(start, start.AddHours(2), LongBefore));
    }

    [Fact]
    public void UkToUtc_ATimeThatHappensTwiceInAutumn_IsReadAsTheLaterOne()
    {
        // The first 01:30 is 00:30 UTC (still summer time); the second is 01:30 UTC. The later is used.
        Assert.Equal(new DateTime(2026, 10, 25, 1, 30, 0), RequestService.UkToUtc(new DateTime(2026, 10, 25, 1, 30, 0)));
    }

    [Theory]
    [InlineData("2026-12-15T09:00:00", "2026-12-15T09:00:00")] // winter: UK time equals UTC
    [InlineData("2026-07-01T09:00:00", "2026-07-01T08:00:00")] // summer: UK time is one hour ahead of UTC
    public void UkToUtc_AllowsForDaylightSaving(string ukLocal, string expectedUtc)
    {
        var utc = RequestService.UkToUtc(DateTime.Parse(ukLocal));

        Assert.Equal(DateTime.Parse(expectedUtc), utc);
    }

    [Fact]
    public void ToUkTime_ReversesUkToUtc()
    {
        var utc = new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc);

        Assert.Equal(new DateTime(2026, 7, 1, 9, 0, 0), RequestService.ToUkTime(utc));
    }

    [Theory]
    [InlineData(1, "MPFT-CS-1")]
    [InlineData(7, "MPFT-CS-7")]
    [InlineData(4002, "MPFT-CS-4002")]
    public void Reference_IsMpftCsFollowedByTheId(int id, string expected)
    {
        Assert.Equal(expected, RequestService.Reference(id));
    }
}
