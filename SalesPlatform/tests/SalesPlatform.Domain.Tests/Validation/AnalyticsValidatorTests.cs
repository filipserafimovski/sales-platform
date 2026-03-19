using SalesPlatform.Domain.Validation;

namespace SalesPlatform.Domain.Tests.Validation;

[TestFixture]
public class AnalyticsValidatorTests
{
    [Test]
    public void EnsureMonthIsClosed_CurrentMonth_Throws()
    {
        var now = DateTime.UtcNow;

        Assert.Throws<InvalidOperationException>(() =>
            AnalyticsValidator.EnsureMonthIsClosed(now.Year, now.Month)
        );
    }

    [Test]
    public void EnsureMonthIsClosed_PastMonth_DoesNotThrow()
    {
        var lastMonth = DateTime.UtcNow.AddMonths(-1);

        Assert.DoesNotThrow(() =>
            AnalyticsValidator.EnsureMonthIsClosed(lastMonth.Year, lastMonth.Month)
        );
    }
}
