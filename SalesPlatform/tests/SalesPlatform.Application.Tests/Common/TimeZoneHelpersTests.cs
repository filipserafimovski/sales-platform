using SalesPlatform.Application.Common;

namespace SalesPlatform.Application.Tests.Common;

[TestFixture]
public sealed class TimeZoneHelpersTests
{
    [Test]
    public void Resolve_ReturnsUtc_WhenTimeZoneIsInvalid()
    {
        var result = TimeZoneHelpers.Resolve("Not/A_TimeZone");

        Assert.That(result, Is.EqualTo(TimeZoneInfo.Utc));
    }

    [Test]
    public void FormatDateTime_TreatsUnspecifiedValueAsUtc()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Skopje");
        var value = new DateTime(2026, 5, 15, 13, 0, 0);

        var result = TimeZoneHelpers.FormatDateTime(value, timeZone);

        Assert.That(result, Is.EqualTo("2026-05-15 15:00:00"));
    }

    [Test]
    public void FormatDateKey_UsesTargetTimeZoneCalendarDate()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Skopje");
        var value = new DateTime(2026, 4, 30, 22, 0, 0, DateTimeKind.Utc);

        var result = TimeZoneHelpers.FormatDateKey(value, timeZone);

        Assert.That(result, Is.EqualTo("20260501"));
    }

    [Test]
    public void FormatDate_PreservesLocalDate_WhenValueKindIsLocal()
    {
        var value = new DateTime(2026, 5, 15, 23, 59, 59, DateTimeKind.Local);

        var result = TimeZoneHelpers.FormatDate(value, TimeZoneInfo.Local);

        Assert.That(result, Is.EqualTo("2026-05-15"));
    }

    [Test]
    public void GetUtcDayRange_UsesTargetTimeZoneCalendarDay()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Skopje");
        var timestamp = new DateTime(2026, 5, 15, 12, 0, 0, DateTimeKind.Utc);

        var result = TimeZoneHelpers.GetUtcDayRange(timestamp, timeZone);

        Assert.Multiple(() =>
        {
            Assert.That(
                result.FromUtc,
                Is.EqualTo(new DateTime(2026, 5, 14, 22, 0, 0, DateTimeKind.Utc))
            );
            Assert.That(
                result.ToUtc,
                Is.EqualTo(new DateTime(2026, 5, 15, 22, 0, 0, DateTimeKind.Utc))
            );
        });
    }
}
