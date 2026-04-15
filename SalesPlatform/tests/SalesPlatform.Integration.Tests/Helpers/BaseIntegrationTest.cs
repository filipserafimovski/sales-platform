using SalesPlatform.Infrastructure.Data;
using SalesPlatform.Infrastructure.Redis;

namespace SalesPlatform.Integration.Tests.Helpers
{
    [NonParallelizable]
    public abstract class BaseIntegrationTest
    {
        protected DbConnectionFactory Factory = null!;
        protected UnitOfWork UnitOfWork = null!;
        protected NoOpCache Cache = null!;

        [SetUp]
        public async Task SetUp()
        {
            Factory = new DbConnectionFactory("SALESPLATFORM_TEST_DB_CONNECTION");
            UnitOfWork = await UnitOfWork.CreateAsync(Factory);
            Cache = new NoOpCache();

            await CleanDatabaseAsync();
        }

        [TearDown]
        public async Task TearDown()
        {
            await CleanDatabaseAsync();
            await UnitOfWork.DisposeAsync();
        }

        private async Task CleanDatabaseAsync()
        {
            var sql = $"""
                SET FOREIGN_KEY_CHECKS=0;
                TRUNCATE TABLE analytics_ActivityReports;
                TRUNCATE TABLE analytics_Leaderboard;
                TRUNCATE TABLE analytics_MonthlySummaries;
                TRUNCATE TABLE operations_OrderItems;
                TRUNCATE TABLE operations_Orders;
                TRUNCATE TABLE sales_FollowUps;
                TRUNCATE TABLE sales_Leads;
                TRUNCATE TABLE sales_NoCallList;
                TRUNCATE TABLE sales_Contacts;
                TRUNCATE TABLE operations_Companies;
                TRUNCATE TABLE operations_Employees;
                SET FOREIGN_KEY_CHECKS=1;
                """;

            await using var db = await Factory.OpenConnectionAsync();
            await using var cmd = db.CreateCommand(sql);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
