using System.Text;
using SalesPlatform.Application.Abstractions;
using SalesPlatform.Application.Analytics.Queries;

namespace SalesPlatform.Application.Jobs
{
    // ToDo: Remove once legit background jobs are implemented, this serves as an example
    public class DailySummaryJob(IDispatcher dispatcher) : IPlainBackgroundJob
    {
        public async Task ExecuteAsync()
        {
            Console.WriteLine($"DailySummaryJob started at {DateTimeOffset.Now}");

            var sb = new StringBuilder();

            // Monthly top 5 products
            sb.AppendLine("\nTop 5 products last month:");
            var topProducts = await dispatcher.Send(
                new GetHighestGrossingProductsQuery(
                    5,
                    DateTime.UtcNow.AddMonths(-1),
                    DateTime.UtcNow
                )
            );
            foreach (var p in topProducts)
            {
                sb.AppendLine($"{p.ProductName} — {p.Revenue:C}");
            }

            // Revenue by sales rep
            sb.AppendLine("\nRevenue by sales rep last month:");
            var revenue = await dispatcher.Send(
                new GetRevenueBySalesRepQuery(DateTime.UtcNow.AddMonths(-1), DateTime.UtcNow)
            );
            foreach (var r in revenue)
            {
                sb.AppendLine($"{r.SalesRepId} — {r.Revenue:C}");
            }

            // Daily logged leads last month
            var dailyLoggedLeads = await dispatcher.Send(
                new GetDailyLoggedLeadsQuery(DateTime.UtcNow.AddMonths(-1), DateTime.UtcNow)
            );
            foreach (var dailyLogged in dailyLoggedLeads)
            {
                sb.AppendLine($"\nLeads logged on {dailyLogged.Date}: {dailyLogged.Count}");
            }

            // Average follow-ups until decision
            var avgFollowUps = await dispatcher.Send(new GetAverageFollowUpsUntilDecisionQuery());
            sb.AppendLine($"\nAverage follow-ups until decision: {avgFollowUps:F2}");

            Console.WriteLine(sb.ToString());
            Console.WriteLine($"DailySummaryJob completed at {DateTimeOffset.Now}");
        }
    }
}
