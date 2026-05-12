using Bogus;
using MySqlConnector;
using SalesPlatform.Application.Common;

namespace SalesPlatform.Tools.DataSeeder;

public static class Program
{
    private const int SalesRepRole = 0;
    private const int ManagerRole = 1;
    private const int AdminRole = 2;
    private const int IndustryOther = 4;
    private const int LeadStatusContacted = 1;
    private const int LeadStatusQualified = 2;
    private const int LeadStatusLost = 3;
    private const int LeadStatusWon = 4;
    private const int ManagersCount = 3;
    private const int SalesRepsCount = 30;
    private const int CompaniesCount = 100;
    private const int ContactsCount = 10_000;
    private const int LeadsCount = 20_000;
    private const int ProductsCount = 5;
    private const string SeedCustomIndustryName = "Utilities";
    private static readonly DateTime Now = DateTime.UtcNow;
    private const string DefaultSeedPassword = "Admin123!";
    private static readonly string AdminEmail = GetSetting(
        "SALESPLATFORM_SEED_ADMIN_EMAIL",
        "admin@sales-platform.test"
    );
    private static readonly string AdminPasswordHash = BCrypt.Net.BCrypt.HashPassword(
        GetSetting("SALESPLATFORM_SEED_ADMIN_PASSWORD", DefaultSeedPassword)
    );
    private static readonly string DefaultEmployeePasswordHash = BCrypt.Net.BCrypt.HashPassword(
        DefaultSeedPassword
    );
    private static readonly string DemoManagerName = GetSetting(
        "SALESPLATFORM_SEED_MANAGER_NAME",
        "Demo Manager"
    );
    private static readonly string DemoManagerEmail = GetSetting(
        "SALESPLATFORM_SEED_MANAGER_EMAIL",
        "manager@sales-platform.test"
    );
    private static readonly string DemoManagerPasswordHash = BCrypt.Net.BCrypt.HashPassword(
        GetSetting("SALESPLATFORM_SEED_MANAGER_PASSWORD", DefaultSeedPassword)
    );
    private static readonly string DemoSalesRepName = GetSetting(
        "SALESPLATFORM_SEED_SALESREP_NAME",
        "Demo Sales Rep"
    );
    private static readonly string DemoSalesRepEmail = GetSetting(
        "SALESPLATFORM_SEED_SALESREP_EMAIL",
        "salesrep@sales-platform.test"
    );
    private static readonly string DemoSalesRepPasswordHash = BCrypt.Net.BCrypt.HashPassword(
        GetSetting("SALESPLATFORM_SEED_SALESREP_PASSWORD", DefaultSeedPassword)
    );

    private record ContactRow(long Id, DateTime CreatedAt);

    private record LeadRow(
        long Id,
        long ContactId,
        long SalesRepId,
        int Status,
        DateTime CreatedAt
    );

    private record OrderInfo(long SalesRepId, int ItemCount);

    public static void Main()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "SALESPLATFORM_DEFAULT_CONNECTION"
        );
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new Exception("Missing connection string");
        }

        using var connection = new MySqlConnection(connectionString);
        connection.Open();

        if (AlreadySeeded(connection))
        {
            Console.WriteLine("Already seeded.");
            return;
        }

        var faker = new Faker();
        var (timeWindowStart, timeWindowEnd) = GetTimeWindow();

        using var transaction = connection.BeginTransaction();
        try
        {
            Console.WriteLine("Seeding SalesPlatform Data...");

            var productIds = InsertProducts(connection, transaction, faker);

            var adminId = InsertAdmin(
                connection,
                transaction,
                faker,
                productIds,
                timeWindowStart,
                timeWindowEnd
            );

            var managerIds = InsertManagers(
                connection,
                transaction,
                faker,
                adminId,
                productIds,
                timeWindowStart,
                timeWindowEnd
            );

            var (salesRepIds, salesRepProductMap, salesRepManagerMap) = InsertSalesReps(
                connection,
                transaction,
                faker,
                managerIds,
                productIds,
                timeWindowStart,
                timeWindowEnd
            );

            var companyIds = InsertCompanies(connection, transaction, faker);

            var contacts = InsertContacts(
                connection,
                transaction,
                faker,
                companyIds,
                salesRepIds,
                timeWindowStart,
                timeWindowEnd
            );

            var leads = InsertLeads(
                connection,
                transaction,
                faker,
                contacts,
                salesRepIds,
                timeWindowEnd
            );

            ApplyNoCallList(connection, transaction, leads, companyIds, faker);

            UpdateContactLastContactedFromLeads(connection, transaction, leads);

            var (leadConversionMap, wonLeadIds) = InsertFollowUps(
                connection,
                transaction,
                faker,
                leads,
                salesRepManagerMap
            );

            InsertOrders(
                connection,
                transaction,
                faker,
                leads,
                salesRepProductMap,
                salesRepManagerMap,
                leadConversionMap,
                wonLeadIds
            );
            UpsertCurrentQuarterLeaderboard(connection, transaction);

            transaction.Commit();

            Console.WriteLine("DONE.");
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    #region Main Seeding Methods

    private static long InsertAdmin(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker,
        List<long> productIds,
        DateTime start,
        DateTime end
    )
    {
        using var cmd = new MySqlCommand(
            """
            INSERT INTO operations_Employees (Name, Email, PasswordHash, Role, CurrentProductId, CreatedAt)
            VALUES ('Super Admin', @email, @pwd, @role, @product, @created);
            SELECT LAST_INSERT_ID();
            """,
            connection,
            transaction
        );

        cmd.Parameters.AddWithValue("@email", AdminEmail);
        cmd.Parameters.AddWithValue("@pwd", AdminPasswordHash);
        cmd.Parameters.AddWithValue("@role", AdminRole);
        cmd.Parameters.AddWithValue("@product", RandomFrom(productIds, faker));
        cmd.Parameters.AddWithValue("@created", faker.Date.Between(start, end));

        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    private static List<long> InsertManagers(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker,
        long adminId,
        List<long> productIds,
        DateTime start,
        DateTime end
    )
    {
        var managerRows = new List<object[]>();
        var demoManagerCreatedAt = faker.Date.Between(start, end);

        managerRows.Add([
            DemoManagerName,
            DemoManagerEmail,
            DemoManagerPasswordHash,
            ManagerRole,
            adminId,
            RandomFrom(productIds, faker),
            demoManagerCreatedAt,
        ]);

        for (var i = 2; i <= ManagersCount; i++)
        {
            var managerFullName = faker.Name.FullName();
            var nameParts = managerFullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var firstName = nameParts[0];
            var lastName = nameParts[^1];

            managerRows.Add([
                managerFullName,
                $"{firstName.ToLower()}.{lastName.ToLower()}.{i}@sales-platform.com",
                DefaultEmployeePasswordHash,
                ManagerRole,
                adminId,
                RandomFrom(productIds, faker),
                faker.Date.Between(start, end),
            ]);
        }

        return BulkInsert(
            connection,
            transaction,
            "operations_Employees",
            ["Name", "Email", "PasswordHash", "Role", "ManagerId", "CurrentProductId", "CreatedAt"],
            managerRows
        );
    }

    private static (List<long>, Dictionary<long, long>, Dictionary<long, long>) InsertSalesReps(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker,
        List<long> managerIds,
        List<long> productIds,
        DateTime start,
        DateTime end
    )
    {
        var salesRepRows = new List<object[]>();
        var assignedProducts = new List<long>();
        var assignedManagers = new List<long>();
        var demoManagerId = managerIds.First();
        var demoSalesRepProductId = RandomFrom(productIds, faker);

        assignedProducts.Add(demoSalesRepProductId);
        assignedManagers.Add(demoManagerId);
        salesRepRows.Add([
            DemoSalesRepName,
            DemoSalesRepEmail,
            DemoSalesRepPasswordHash,
            SalesRepRole,
            demoManagerId,
            demoSalesRepProductId,
            faker.Date.Between(start, end),
        ]);

        for (var i = 1; i < SalesRepsCount; i++)
        {
            var productId = RandomFrom(productIds, faker);
            var managerId = RandomFrom(managerIds, faker);
            assignedProducts.Add(productId);
            assignedManagers.Add(managerId);

            var repFullName = faker.Name.FullName();
            var nameParts = repFullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var firstName = nameParts[0];
            var lastName = nameParts[^1];

            salesRepRows.Add([
                repFullName,
                $"{firstName.ToLower()}.{lastName.ToLower()}.{i}@sales-platform.com",
                DefaultEmployeePasswordHash,
                SalesRepRole,
                managerId,
                productId,
                faker.Date.Between(start, end),
            ]);
        }

        var salesRepIds = BulkInsert(
            connection,
            transaction,
            "operations_Employees",
            ["Name", "Email", "PasswordHash", "Role", "ManagerId", "CurrentProductId", "CreatedAt"],
            salesRepRows
        );

        var salesRepProductMap = new Dictionary<long, long>();
        var salesRepManagerMap = new Dictionary<long, long>();
        for (var i = 0; i < salesRepIds.Count; i++)
        {
            salesRepProductMap[salesRepIds[i]] = assignedProducts[i];
            salesRepManagerMap[salesRepIds[i]] = assignedManagers[i];
        }

        return (salesRepIds, salesRepProductMap, salesRepManagerMap);
    }

    private static List<long> InsertProducts(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker
    )
    {
        var productRows = new List<object[]>();

        for (var i = 1; i <= ProductsCount; i++)
        {
            productRows.Add([
                $"{faker.Commerce.ProductName()} {i}",
                faker.Commerce.ProductDescription(),
                faker.Random.Decimal(8, 35),
            ]);
        }

        return BulkInsert(
            connection,
            transaction,
            "operations_Products",
            ["Name", "Description", "Price"],
            productRows
        );
    }

    private static List<long> InsertCompanies(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker
    )
    {
        var companyRows = new List<object[]>();

        companyRows.Add(["Atlas Electricity", IndustryOther, SeedCustomIndustryName]);

        for (var i = 0; i < CompaniesCount - 1; i++)
        {
            companyRows.Add([
                $"{faker.Company.CompanyName()} {i + 1}",
                faker.Random.Int(0, 3),
                DBNull.Value,
            ]);
        }

        return BulkInsert(
            connection,
            transaction,
            "operations_Companies",
            ["Name", "Industry", "CustomIndustryName"],
            companyRows
        );
    }

    private static List<ContactRow> InsertContacts(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker,
        List<long> companyIds,
        List<long> salesRepIds,
        DateTime start,
        DateTime end
    )
    {
        var contactRows = new List<object[]>();

        for (var i = 0; i < ContactsCount; i++)
        {
            var createdAt = faker.Date.Between(start, end);

            var contactFullName = faker.Name.FullName();
            var nameParts = contactFullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var firstName = nameParts[0];
            var lastName = nameParts[^1];

            contactRows.Add([
                RandomFrom(companyIds, faker),
                contactFullName,
                $"{firstName.ToLower()}.{lastName.ToLower()}.{i}@seed.com",
                faker.Phone.PhoneNumber(),
                RandomFrom(salesRepIds, faker),
                createdAt,
            ]);
        }

        var contactIds = BulkInsert(
            connection,
            transaction,
            "sales_Contacts",
            ["CompanyId", "Name", "Email", "Phone", "CreatedBy", "CreatedAt"],
            contactRows
        );

        return contactIds.Select((t, i) => new ContactRow(t, (DateTime)contactRows[i][5])).ToList();
    }

    private static List<LeadRow> InsertLeads(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker,
        List<ContactRow> contacts,
        List<long> salesRepIds,
        DateTime end
    )
    {
        var leadRows = new List<object[]>();
        var activeContactIds = new HashSet<long>();
        var lastContactMap = new Dictionary<long, DateTime>();

        var tempLeadData =
            new List<(long contactId, long salesRepId, int status, DateTime createdAt)>();

        for (var i = 0; i < LeadsCount; i++)
        {
            var result = EnsureNoContactInLast30Days(contacts, faker, end, lastContactMap);
            if (result == null)
            {
                continue;
            }

            var (contact, _) = result.Value;
            var status = PickSeedLeadStatus(contact.Id, activeContactIds, faker);
            var createdAt = GenerateLeadCreatedAt(contact, status, end, faker);

            var assignedRepId = RandomFrom(salesRepIds, faker);

            leadRows.Add([contact.Id, assignedRepId, status, createdAt]);
            if (!lastContactMap.TryGetValue(contact.Id, out var existing) || createdAt > existing)
            {
                lastContactMap[contact.Id] = createdAt;
            }

            tempLeadData.Add((contact.Id, assignedRepId, status, createdAt));
        }

        var leadIds = BulkInsert(
            connection,
            transaction,
            "sales_Leads",
            ["ContactId", "SalesRepId", "Status", "CreatedAt"],
            leadRows
        );

        var leads = new List<LeadRow>();

        for (var i = 0; i < leadIds.Count; i++)
        {
            var t = tempLeadData[i];
            leads.Add(new LeadRow(leadIds[i], t.contactId, t.salesRepId, t.status, t.createdAt));
        }

        return leads;
    }

    private static void ApplyNoCallList(
        MySqlConnection connection,
        MySqlTransaction transaction,
        List<LeadRow> leads,
        List<long> companyIds,
        Faker faker
    )
    {
        var noCallRows = new List<object[]>();
        var today = DateTime.UtcNow.Date;

        BuildNoCallRows(leads, companyIds, faker, today, noCallRows);

        if (noCallRows.Count == 0)
        {
            return;
        }

        InsertNoCallRows(connection, transaction, noCallRows);
    }

    private static void UpdateContactLastContactedFromLeads(
        MySqlConnection connection,
        MySqlTransaction transaction,
        List<LeadRow> leads
    )
    {
        var lastContactedMap = leads
            .Where(l => l.Status == LeadStatusContacted)
            .GroupBy(l => l.ContactId)
            .ToDictionary(g => g.Key, g => g.Max(x => x.CreatedAt).ClampTo(Now));

        UpdateContactLastContacted(connection, transaction, lastContactedMap);
    }

    private static (
        Dictionary<long, DateTime> leadConversionMap,
        HashSet<long> wonLeadIds
    ) InsertFollowUps(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker,
        List<LeadRow> leads,
        IReadOnlyDictionary<long, long> salesRepManagerMap
    )
    {
        var followUpRows = new List<object[]>();
        var lastContactedMap = new Dictionary<long, DateTime>();
        var leadConversionMap = new Dictionary<long, DateTime>();

        foreach (var lead in leads)
        {
            GenerateFollowUpsForLead(
                lead,
                faker,
                salesRepManagerMap,
                followUpRows,
                lastContactedMap,
                leadConversionMap
            );
        }

        BulkInsert(
            connection,
            transaction,
            "sales_FollowUps",
            ["LeadId", "AssignedTo", "DueAt", "Notes", "CompletedAt", "CreatedAt"],
            followUpRows
        );

        UpdateContactLastContacted(connection, transaction, lastContactedMap);

        var wonLeadIds = UpdateLeadStatusesFromConversions(
            connection,
            transaction,
            leads,
            leadConversionMap
        );

        UpdateStaleLeads(connection, transaction, leads, lastContactedMap, leadConversionMap);

        return (leadConversionMap, wonLeadIds);
    }

    private static void InsertOrders(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker,
        List<LeadRow> leads,
        Dictionary<long, long> salesRepProductMap,
        Dictionary<long, long> salesRepManagerMap,
        Dictionary<long, DateTime> leadConversionMap,
        ISet<long> wonLeadIds
    )
    {
        var orderRows = new List<object[]>();
        var orderInfos = new List<OrderInfo>();

        BuildOrders(
            leads,
            salesRepManagerMap,
            leadConversionMap,
            wonLeadIds,
            faker,
            orderRows,
            orderInfos
        );

        var orderIds = BulkInsert(
            connection,
            transaction,
            "operations_Orders",
            ["LeadId", "SalesRepId", "OverseenByManagerId", "TotalAmount", "CreatedAt"],
            orderRows
        );

        var orderItemRows = new List<object[]>();
        var orderTotals = new Dictionary<long, decimal>();

        BuildOrderItemsAndTotals(
            orderIds,
            orderInfos,
            salesRepProductMap,
            faker,
            orderItemRows,
            orderTotals
        );

        BulkInsert(
            connection,
            transaction,
            "operations_OrderItems",
            ["OrderId", "ProductId", "Quantity", "UnitPrice", "DiscountPercent"],
            orderItemRows
        );

        UpdateOrderTotals(connection, transaction, orderTotals);
    }

    #endregion

    #region Helpers

    private static (DateTime start, DateTime end) GetTimeWindow()
    {
        var end = DateTime.UtcNow;
        return (end.AddMonths(-6), end);
    }

    private static (DateTime start, DateTime end) GetQuarterRange(DateTime referenceDate)
    {
        var quarter = (referenceDate.Month - 1) / 3;
        var start = new DateTime(referenceDate.Year, quarter * 3 + 1, 1);
        return (start, start.AddMonths(3));
    }

    private static bool AlreadySeeded(MySqlConnection connection)
    {
        using var cmd = new MySqlCommand("SELECT COUNT(*) FROM operations_Employees;", connection);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    private static List<long> BulkInsert(
        MySqlConnection connection,
        MySqlTransaction transaction,
        string table,
        string[] columns,
        List<object[]> rows,
        int batchSize = 500
    )
    {
        var insertedIds = new List<long>();

        for (var i = 0; i < rows.Count; i += batchSize)
        {
            var batchRows = rows.Skip(i).Take(batchSize).ToList();

            var cmd = new MySqlCommand { Connection = connection, Transaction = transaction };

            var valuesSql = new List<string>();
            var paramIndex = 0;

            foreach (var row in batchRows)
            {
                var rowParams = new List<string>();

                foreach (var value in row)
                {
                    var paramName = $"@p{paramIndex++}";
                    cmd.Parameters.AddWithValue(paramName, value);
                    rowParams.Add(paramName);
                }

                valuesSql.Add($"({string.Join(",", rowParams)})");
            }

            cmd.CommandText = $"""
                INSERT INTO {table} ({string.Join(",", columns)})
                VALUES {string.Join(",", valuesSql)};
                SELECT LAST_INSERT_ID();
                """;

            var firstInsertedId = Convert.ToInt64(cmd.ExecuteScalar());

            for (var j = 0; j < batchRows.Count; j++)
            {
                insertedIds.Add(firstInsertedId + j);
            }
        }

        return insertedIds;
    }

    private static T RandomFrom<T>(IReadOnlyList<T> list, Faker faker) =>
        list[faker.Random.Int(0, list.Count - 1)];

    private static void UpdateContactLastContacted(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Dictionary<long, DateTime> lastContactedUpdates
    )
    {
        foreach (var chunk in lastContactedUpdates.Chunk(500))
        {
            var cmd = new MySqlCommand { Connection = connection, Transaction = transaction };

            var casesSql = new List<string>();
            var idParams = new List<string>();
            var paramIndex = 0;

            foreach (var kv in chunk)
            {
                var idParam = $"@id{paramIndex}";
                var valParam = $"@val{paramIndex}";

                cmd.Parameters.AddWithValue(idParam, kv.Key);
                cmd.Parameters.AddWithValue(valParam, kv.Value);

                casesSql.Add($"WHEN Id = {idParam} THEN {valParam}");
                idParams.Add(idParam);
                paramIndex++;
            }

            cmd.CommandText = $"""
                UPDATE sales_Contacts
                SET LastContactedOn = CASE {string.Join(" ", casesSql)} END
                WHERE Id IN ({string.Join(",", idParams)});
                """;

            cmd.ExecuteNonQuery();
        }
    }

    private static void GenerateFollowUpsForLead(
        LeadRow lead,
        Faker faker,
        IReadOnlyDictionary<long, long> salesRepManagerMap,
        List<object[]> followUpRows,
        Dictionary<long, DateTime> lastContactedMap,
        Dictionary<long, DateTime> leadConversionMap
    )
    {
        var followUpCount = GetFollowUpCount(lead, faker);

        if (followUpCount == 0)
        {
            return;
        }

        for (var i = 0; i < followUpCount; i++)
        {
            var isLast = i == followUpCount - 1;
            var followUpCreatedAt = GenerateFollowUpCreatedAt(lead, faker, i, followUpCount);
            var completedAt = GenerateCompletedAt(lead, faker, followUpCreatedAt, isLast);

            followUpRows.Add(
                CreateFollowUpRow(lead, faker, salesRepManagerMap, followUpCreatedAt, completedAt)
            );

            UpdateLastContacted(lastContactedMap, lead.ContactId, completedAt ?? followUpCreatedAt);

            if (isLast && completedAt.HasValue && lead.Status is LeadStatusWon or LeadStatusLost)
            {
                leadConversionMap[lead.Id] = completedAt.Value;
            }
        }
    }

    private static int GetFollowUpCount(LeadRow lead, Faker faker)
    {
        return lead.Status switch
        {
            LeadStatusContacted => faker.Random.Int(0, 1),
            LeadStatusQualified => faker.Random.Int(1, 3),
            LeadStatusLost => faker.Random.Int(2, 4),
            LeadStatusWon => faker.Random.Int(3, 5),
            _ => 1,
        };
    }

    private static DateTime? GenerateCompletedAt(
        LeadRow lead,
        Faker faker,
        DateTime createdAt,
        bool isLast
    )
    {
        if (lead.Status == LeadStatusContacted)
        {
            return isLast ? null : createdAt.AddHours(faker.Random.Int(2, 18)).ClampTo(Now);
        }

        if (lead.Status == LeadStatusQualified && isLast && faker.Random.Bool(0.55f))
        {
            return null;
        }

        if (!isLast)
        {
            return createdAt.AddHours(faker.Random.Int(4, 48)).ClampTo(Now);
        }

        return createdAt.AddHours(faker.Random.Int(6, 72)).ClampTo(Now);
    }

    private static object[] CreateFollowUpRow(
        LeadRow lead,
        Faker faker,
        IReadOnlyDictionary<long, long> salesRepManagerMap,
        DateTime createdAt,
        DateTime? completedAt
    )
    {
        var dueAt = completedAt ?? GeneratePendingDueAt(lead, faker);
        var assignedTo = PickFollowUpAssignee(lead, faker, salesRepManagerMap);

        return
        [
            lead.Id,
            assignedTo,
            dueAt,
            faker.Lorem.Sentence(),
            completedAt ?? (object)DBNull.Value,
            createdAt,
        ];
    }

    private static long PickFollowUpAssignee(
        LeadRow lead,
        Faker faker,
        IReadOnlyDictionary<long, long> salesRepManagerMap
    )
    {
        if (!salesRepManagerMap.TryGetValue(lead.SalesRepId, out var managerId))
        {
            return lead.SalesRepId;
        }

        var teammateIds = salesRepManagerMap
            .Where(entry => entry.Value == managerId)
            .Select(entry => entry.Key)
            .Where(id => id != lead.SalesRepId)
            .ToList();

        if (teammateIds.Count == 0 || !faker.Random.Bool(0.2f))
        {
            return lead.SalesRepId;
        }

        return RandomFrom(teammateIds, faker);
    }

    private static DateTime GeneratePendingDueAt(LeadRow lead, Faker faker)
    {
        if (lead.Status != LeadStatusQualified)
        {
            var offset = RandomFrom([1, 1, 2, 3, 5, 7], faker);
            return Now
                .Date.AddDays(offset)
                .AddHours(faker.Random.Int(9, 16))
                .AddMinutes(faker.Random.Int(0, 3) * 15);
        }

        var dayOffset = RandomFrom([-3, -1, 0, 0, 0, 1, 2, 3, 5, 7, 10, 14], faker);
        var hour =
            dayOffset == 0
                ? faker.Random.Bool()
                    ? faker.Random.Int(8, Math.Max(8, Now.Hour - 1))
                    : faker.Random.Int(Math.Min(Now.Hour + 1, 23), 23)
                : faker.Random.Int(8, 17);
        var minute = faker.Random.Int(0, 3) * 15;

        return Now.Date.AddDays(dayOffset).AddHours(hour).AddMinutes(minute);
    }

    private static void UpdateLastContacted(
        Dictionary<long, DateTime> map,
        long contactId,
        DateTime createdAt
    )
    {
        if (!map.TryGetValue(contactId, out var existing) || createdAt > existing)
        {
            map[contactId] = createdAt.ClampTo(Now);
        }
    }

    private static HashSet<long> UpdateLeadStatusesFromConversions(
        MySqlConnection connection,
        MySqlTransaction transaction,
        List<LeadRow> leads,
        Dictionary<long, DateTime> leadConversionMap
    )
    {
        if (!leadConversionMap.Any())
        {
            return [];
        }

        var convertedLeadIds = leadConversionMap.Keys.ToHashSet();
        var wonLeads = leads
            .Where(lead => convertedLeadIds.Contains(lead.Id) && lead.Status == LeadStatusWon)
            .Select(lead => lead.Id)
            .ToList();
        var lostLeads = leads
            .Where(lead => convertedLeadIds.Contains(lead.Id) && lead.Status == LeadStatusLost)
            .Select(lead => lead.Id)
            .ToList();

        ExecuteStatusUpdate(connection, transaction, wonLeads, LeadStatusWon);
        ExecuteStatusUpdate(connection, transaction, lostLeads, LeadStatusLost);

        return [.. wonLeads];
    }

    private static void ExecuteStatusUpdate(
        MySqlConnection connection,
        MySqlTransaction transaction,
        List<long> ids,
        int status
    )
    {
        if (!ids.Any())
        {
            return;
        }

        var cmd = new MySqlCommand(
            $"UPDATE sales_Leads SET Status = {status} WHERE Id IN ({string.Join(",", ids)})",
            connection,
            transaction
        );

        cmd.ExecuteNonQuery();
    }

    private static void UpdateStaleLeads(
        MySqlConnection connection,
        MySqlTransaction transaction,
        List<LeadRow> leads,
        Dictionary<long, DateTime> lastContactedMap,
        Dictionary<long, DateTime> leadConversionMap
    )
    {
        var staleLeads = leads
            .Where(l => !leadConversionMap.ContainsKey(l.Id))
            .Where(l =>
                lastContactedMap.TryGetValue(l.ContactId, out var lastContact)
                && (Now - lastContact).TotalDays >= 7
            )
            .Select(l => l.Id)
            .ToList();

        ExecuteStatusUpdate(connection, transaction, staleLeads, LeadStatusLost);
    }

    private static void BuildOrders(
        List<LeadRow> leads,
        Dictionary<long, long> salesRepManagerMap,
        Dictionary<long, DateTime> leadConversionMap,
        ISet<long> wonLeadIds,
        Faker faker,
        List<object[]> orderRows,
        List<OrderInfo> orderInfos
    )
    {
        foreach (var lead in leads)
        {
            if (
                !leadConversionMap.TryGetValue(lead.Id, out var conversionDate)
                || !wonLeadIds.Contains(lead.Id)
            )
            {
                continue;
            }

            var orderCreatedAt = faker
                .Date.Between(conversionDate, conversionDate.AddDays(3))
                .ClampTo(Now);

            var itemCount = faker.Random.Int(1, 5);

            var overseenByManagerId = salesRepManagerMap.TryGetValue(
                lead.SalesRepId,
                out var managerId
            )
                ? (object)managerId
                : DBNull.Value;
            orderRows.Add([lead.Id, lead.SalesRepId, overseenByManagerId, 0m, orderCreatedAt]);
            orderInfos.Add(new OrderInfo(lead.SalesRepId, itemCount));
        }
    }

    private static void BuildOrderItemsAndTotals(
        List<long> orderIds,
        List<OrderInfo> orderInfos,
        Dictionary<long, long> salesRepProductMap,
        Faker faker,
        List<object[]> orderItemRows,
        Dictionary<long, decimal> orderTotals
    )
    {
        for (var i = 0; i < orderIds.Count; i++)
        {
            var orderId = orderIds[i];
            var info = orderInfos[i];
            var productId = salesRepProductMap[info.SalesRepId];

            orderTotals[orderId] = 0m;

            for (var j = 0; j < info.ItemCount; j++)
            {
                var qty = faker.Random.Int(1, 10);
                var price = faker.Random.Decimal(8, 35);
                var discountPercent = faker.Random.Int(0, 30);

                orderItemRows.Add([orderId, productId, qty, price, discountPercent]);

                var gross = qty * price;
                var discountAmount = gross * discountPercent / 100m;
                var net = gross - discountAmount;

                orderTotals[orderId] += Math.Round(net, 2, MidpointRounding.AwayFromZero);
            }
        }
    }

    private static void UpdateOrderTotals(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Dictionary<long, decimal> orderTotals
    )
    {
        foreach (var chunk in orderTotals.Chunk(500))
        {
            var cmd = new MySqlCommand { Connection = connection, Transaction = transaction };

            var casesSql = new List<string>();
            var idParams = new List<string>();
            var paramIndex = 0;

            foreach (var kv in chunk)
            {
                var idParam = $"@id{paramIndex}";
                var valParam = $"@val{paramIndex}";

                cmd.Parameters.AddWithValue(idParam, kv.Key);
                cmd.Parameters.AddWithValue(valParam, kv.Value);

                casesSql.Add($"WHEN Id = {idParam} THEN {valParam}");
                idParams.Add(idParam);

                paramIndex++;
            }

            cmd.CommandText = $"""
                UPDATE operations_Orders
                SET TotalAmount = CASE {string.Join(" ", casesSql)} END
                WHERE Id IN ({string.Join(",", idParams)});
                """;

            cmd.ExecuteNonQuery();
        }
    }

    private static void UpsertCurrentQuarterLeaderboard(
        MySqlConnection connection,
        MySqlTransaction transaction
    )
    {
        var (start, end) = GetQuarterRange(Now);

        using var cmd = new MySqlCommand(
            """
            INSERT INTO analytics_Leaderboard (
                PeriodStart,
                PeriodEnd,
                EmployeeId,
                Revenue
            )
            SELECT
                @start,
                @end,
                o.SalesRepId,
                SUM(o.TotalAmount)
            FROM operations_Orders o
            WHERE o.CreatedAt >= @start
              AND o.CreatedAt < @end
            GROUP BY o.SalesRepId
            ON DUPLICATE KEY UPDATE
                Revenue = VALUES(Revenue);
            """,
            connection,
            transaction
        );

        cmd.Parameters.AddWithValue("@start", start);
        cmd.Parameters.AddWithValue("@end", end);
        cmd.ExecuteNonQuery();
    }

    private static void BuildNoCallRows(
        List<LeadRow> leads,
        List<long> companyIds,
        Faker faker,
        DateTime today,
        List<object[]> noCallRows
    )
    {
        foreach (var lead in leads.Where(x => x.Status == LeadStatusContacted))
        {
            var expiresAt = lead.CreatedAt.AddDays(30);

            // Skip expired entries (recurring job would've cleaned them up already)
            if (expiresAt < today)
            {
                continue;
            }

            if (faker.Random.Bool(0.02f)) // 50:1 contact-to-company ratio on NCL
            {
                noCallRows.Add([
                    DBNull.Value,
                    RandomFrom(companyIds, faker),
                    "Company Opt-out",
                    lead.SalesRepId,
                    lead.CreatedAt,
                    DBNull.Value,
                ]);
            }
            else
            {
                noCallRows.Add([
                    lead.ContactId,
                    DBNull.Value,
                    "Auto",
                    lead.SalesRepId,
                    lead.CreatedAt,
                    expiresAt,
                ]);
            }
        }
    }

    private static void InsertNoCallRows(
        MySqlConnection connection,
        MySqlTransaction transaction,
        List<object[]> noCallRows
    )
    {
        foreach (var chunk in noCallRows.Chunk(500))
        {
            var cmd = new MySqlCommand { Connection = connection, Transaction = transaction };

            var valuesSql = new List<string>();
            var paramIndex = 0;

            foreach (var row in chunk)
            {
                var rowParams = new List<string>();

                foreach (var value in row)
                {
                    var paramName = $"@p{paramIndex++}";
                    cmd.Parameters.AddWithValue(paramName, value);
                    rowParams.Add(paramName);
                }

                valuesSql.Add($"({string.Join(",", rowParams)})");
            }

            cmd.CommandText = $"""
                INSERT INTO sales_NoCallList
                (ContactId,CompanyId,Reason,CreatedBy,CreatedAt,ExpiresAt)
                VALUES {string.Join(",", valuesSql)}
                ON DUPLICATE KEY UPDATE
                    ExpiresAt = VALUES(ExpiresAt),
                    CreatedAt = VALUES(CreatedAt),
                    CreatedBy = VALUES(CreatedBy);
                """;

            cmd.ExecuteNonQuery();
        }
    }

    private static (ContactRow contact, DateTime createdAt)? EnsureNoContactInLast30Days(
        List<ContactRow> contacts,
        Faker faker,
        DateTime end,
        Dictionary<long, DateTime> lastContactMap
    )
    {
        var attempts = 0;
        do
        {
            var contact = RandomFrom(contacts, faker);

            var createdAt = faker.Date.Between(contact.CreatedAt, end).ClampTo(Now);

            if (
                !lastContactMap.TryGetValue(contact.Id, out var lastContact)
                || (createdAt - lastContact).TotalDays >= 30
            )
            {
                return (contact, createdAt);
            }

            attempts++;
        } while (attempts < 10);

        return null;
    }

    private static string GetSetting(string name, string defaultValue)
    {
        var value = Environment.GetEnvironmentVariable(name)?.Trim();
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    private static int PickSeedLeadStatus(long contactId, ISet<long> activeContactIds, Faker faker)
    {
        if (!activeContactIds.Contains(contactId) && faker.Random.Bool(0.45f))
        {
            activeContactIds.Add(contactId);
            return faker.Random.Bool(0.45f) ? LeadStatusContacted : LeadStatusQualified;
        }

        return faker.Random.Bool(0.3f) ? LeadStatusWon : LeadStatusLost;
    }

    private static DateTime GenerateLeadCreatedAt(
        ContactRow contact,
        int status,
        DateTime end,
        Faker faker
    )
    {
        var earliest = contact.CreatedAt;

        return status switch
        {
            LeadStatusContacted => RandomBetweenSafe(
                faker,
                MaxDate(earliest, end.AddDays(-21)),
                end
            ),
            LeadStatusQualified => RandomBetweenSafe(
                faker,
                MaxDate(earliest, end.AddDays(-30)),
                end.AddDays(-1)
            ),
            LeadStatusWon => RandomBetweenSafe(faker, earliest, end.AddDays(-10)),
            LeadStatusLost => RandomBetweenSafe(faker, earliest, end.AddDays(-10)),
            _ => RandomBetweenSafe(faker, earliest, end),
        };
    }

    private static DateTime GenerateFollowUpCreatedAt(
        LeadRow lead,
        Faker faker,
        int index,
        int totalCount
    )
    {
        if (lead.Status == LeadStatusQualified)
        {
            if (index == totalCount - 1)
            {
                return RandomBetweenSafe(
                    faker,
                    MaxDate(lead.CreatedAt, Now.AddDays(-6)),
                    MaxDate(lead.CreatedAt, Now.AddHours(-2))
                );
            }

            return RandomBetweenSafe(
                faker,
                lead.CreatedAt,
                MaxDate(lead.CreatedAt.AddDays(1), Now.AddDays(-7))
            );
        }

        if (lead.Status == LeadStatusContacted)
        {
            return RandomBetweenSafe(
                faker,
                lead.CreatedAt,
                MaxDate(lead.CreatedAt.AddHours(2), Now.AddHours(-1))
            );
        }

        var closeWindowEnd = lead.CreatedAt.AddDays(21).ClampTo(Now);
        return RandomBetweenSafe(
            faker,
            lead.CreatedAt,
            MaxDate(lead.CreatedAt.AddHours(6), closeWindowEnd)
        );
    }

    private static DateTime MaxDate(DateTime left, DateTime right) => left >= right ? left : right;

    private static DateTime RandomBetweenSafe(Faker faker, DateTime start, DateTime end)
    {
        var normalizedEnd = end.ClampTo(Now);
        var normalizedStart = start.ClampTo(normalizedEnd);
        return faker.Date.Between(normalizedStart, normalizedEnd).ClampTo(Now);
    }

    #endregion
}
