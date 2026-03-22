using Bogus;
using MySqlConnector;

namespace Tools.DataSeeder;

public static class Program
{
    private const int ManagersCount = 3;
    private const int SalesRepsCount = 30;
    private const int CompaniesCount = 100;
    private const int ContactsCount = 500;
    private const int LeadsCount = 700;
    private const int ProductsCount = 5;

    private const string Password = "$2a$11$T.iSlkK2ZfG7cuoUD8/nW.qywz5jGWjWEs4a/WHkfdvev2QTAvdHK";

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

            var (salesRepIds, salesRepProductMap) = InsertSalesReps(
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

            var leadConversionMap = InsertFollowUps(
                connection,
                transaction,
                faker,
                leads,
                salesRepIds
            );

            InsertOrders(
                connection,
                transaction,
                faker,
                leads,
                salesRepProductMap,
                leadConversionMap
            );

            transaction.Commit();

            Console.WriteLine("DONE.");
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static (DateTime start, DateTime end) GetTimeWindow()
    {
        var end = DateTime.UtcNow;
        return (end.AddMonths(-6), end);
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
            VALUES ('Super Admin', 'admin@company.com', @pwd, 2, @product, @created);
            SELECT LAST_INSERT_ID();
            """,
            connection,
            transaction
        );

        cmd.Parameters.AddWithValue("@pwd", Password);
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

        for (var i = 1; i <= ManagersCount; i++)
        {
            managerRows.Add([
                $"Manager {i}",
                $"manager{i}@company.com",
                Password,
                1,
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

    private static (List<long>, Dictionary<long, long>) InsertSalesReps(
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

        for (var i = 0; i < SalesRepsCount; i++)
        {
            var productId = RandomFrom(productIds, faker);
            assignedProducts.Add(productId);

            salesRepRows.Add([
                faker.Name.FullName(),
                $"rep{i}@seed.com",
                Password,
                0,
                RandomFrom(managerIds, faker),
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
        for (var i = 0; i < salesRepIds.Count; i++)
        {
            salesRepProductMap[salesRepIds[i]] = assignedProducts[i];
        }

        return (salesRepIds, salesRepProductMap);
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
                $"Product {i}",
                faker.Commerce.ProductDescription(),
                faker.Random.Decimal(50, 1000),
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

        for (var i = 0; i < CompaniesCount; i++)
        {
            companyRows.Add([faker.Company.CompanyName(), faker.Random.Int(0, 4)]);
        }

        return BulkInsert(
            connection,
            transaction,
            "operations_Companies",
            ["Name", "Industry"],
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

            contactRows.Add([
                RandomFrom(companyIds, faker),
                faker.Name.FullName(),
                $"contact{i}@seed.com",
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

        var tempLeadData =
            new List<(long contactId, long salesRepId, int status, DateTime createdAt)>();

        for (var i = 0; i < LeadsCount; i++)
        {
            var contact = RandomFrom(contacts, faker);
            var createdAt = faker.Date.Between(contact.CreatedAt, end);

            int status;

            if (!activeContactIds.Contains(contact.Id) && faker.Random.Bool(0.4f))
            {
                status = faker.Random.Bool() ? 1 : 2;
                activeContactIds.Add(contact.Id);
            }
            else
            {
                status = faker.Random.Bool() ? 3 : 1;
            }

            var assignedRepId = RandomFrom(salesRepIds, faker);

            leadRows.Add([contact.Id, assignedRepId, status, createdAt]);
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

        foreach (var lead in leads.Where(x => x.Status == 1))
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

        if (noCallRows.Count == 0)
        {
            return;
        }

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

    private static void UpdateContactLastContactedFromLeads(
        MySqlConnection connection,
        MySqlTransaction transaction,
        List<LeadRow> leads
    )
    {
        var lastContactedMap = leads
            .Where(l => l.Status == 1)
            .GroupBy(l => l.ContactId)
            .ToDictionary(g => g.Key, g => g.Max(x => x.CreatedAt));

        UpdateContactLastContacted(connection, transaction, lastContactedMap);
    }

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

    private static Dictionary<long, DateTime> InsertFollowUps(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker,
        List<LeadRow> leads,
        List<long> salesRepIds
    )
    {
        var followUpRows = new List<object[]>();
        var lastContactedMap = new Dictionary<long, DateTime>();
        var leadConversionMap = new Dictionary<long, DateTime>();
        var now = DateTime.UtcNow;

        foreach (var lead in leads)
        {
            var followUpCount = lead.Status switch
            {
                2 or 4 => faker.Random.Int(1, 4), // Qualified/Won: must have follow-ups
                1 or 3 => faker.Random.Int(0, 2), // Contacted/Lost: may have 0-2
                _ => 1,
            };

            if (followUpCount == 0)
            {
                continue;
            }

            var lastCompleted = lead.CreatedAt;

            for (var i = 0; i < followUpCount; i++)
            {
                var isLast = i == followUpCount - 1;
                DateTime followUpCreatedAt;
                DateTime? completedAt;

                if (!isLast)
                {
                    // Intermediate follow-up: CreatedAt = previous CompletedAt
                    followUpCreatedAt = lastCompleted;

                    // CompletedAt 1–3 days + 1–72 hours after CreatedAt
                    completedAt = followUpCreatedAt.AddHours(faker.Random.Int(1, 72));

                    // Update lastCompleted for next iteration
                    lastCompleted = completedAt.Value;
                }
                else
                {
                    // Last follow-up: CreatedAt = previous CompletedAt
                    followUpCreatedAt = lastCompleted;

                    // May or may not complete
                    completedAt = faker.Random.Bool(0.6f)
                        ? followUpCreatedAt.AddHours(faker.Random.Int(1, 72))
                        : null;

                    if (completedAt.HasValue)
                    {
                        lastCompleted = completedAt.Value;
                    }
                }

                followUpRows.Add([
                    lead.Id,
                    RandomFrom(salesRepIds, faker),
                    followUpCreatedAt.AddDays(2),
                    faker.Lorem.Sentence(),
                    completedAt.HasValue ? completedAt : DBNull.Value,
                    followUpCreatedAt,
                ]);

                // Update last contacted
                if (
                    !lastContactedMap.TryGetValue(lead.ContactId, out var existing)
                    || followUpCreatedAt > existing
                )
                {
                    lastContactedMap[lead.ContactId] = followUpCreatedAt;
                }

                // Track lead conversion if last follow-up completed
                if (isLast && completedAt.HasValue)
                {
                    leadConversionMap[lead.Id] = completedAt.Value;
                }
            }
        }

        BulkInsert(
            connection,
            transaction,
            "sales_FollowUps",
            ["LeadId", "AssignedTo", "DueAt", "Notes", "CompletedAt", "CreatedAt"],
            followUpRows
        );

        UpdateContactLastContacted(connection, transaction, lastContactedMap);

        // Handle leads with last follow-up completed => Won or Lost (bias toward Lost)
        if (leadConversionMap.Any())
        {
            var wonLeads = new List<long>();
            var lostLeads = new List<long>();

            foreach (var leadId in leadConversionMap.Keys)
            {
                if (faker.Random.Bool(0.3f)) // 30% chance Won
                {
                    wonLeads.Add(leadId);
                }
                else
                {
                    lostLeads.Add(leadId);
                }
            }

            if (wonLeads.Any())
            {
                var cmd = new MySqlCommand(
                    "UPDATE sales_Leads SET Status = 4 WHERE Id IN ("
                        + string.Join(",", wonLeads)
                        + ")",
                    connection,
                    transaction
                );
                cmd.ExecuteNonQuery();
            }

            if (lostLeads.Any())
            {
                var cmd = new MySqlCommand(
                    "UPDATE sales_Leads SET Status = 3 WHERE Id IN ("
                        + string.Join(",", lostLeads)
                        + ")",
                    connection,
                    transaction
                );
                cmd.ExecuteNonQuery();
            }
        }

        // Handle stale leads: last follow-up not completed & older than 7 days => Lost
        var staleLeads = leads
            .Where(l => !leadConversionMap.ContainsKey(l.Id))
            .Where(l =>
                lastContactedMap.TryGetValue(l.ContactId, out var lastContact)
                && (now - lastContact).TotalDays >= 7
            )
            .Select(l => l.Id)
            .ToList();

        if (staleLeads.Any())
        {
            var cmd = new MySqlCommand(
                "UPDATE sales_Leads SET Status = 3 WHERE Id IN ("
                    + string.Join(",", staleLeads)
                    + ")",
                connection,
                transaction
            );
            cmd.ExecuteNonQuery();
        }

        return leadConversionMap;
    }

    private static void InsertOrders(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Faker faker,
        List<LeadRow> leads,
        Dictionary<long, long> salesRepProductMap,
        Dictionary<long, DateTime> leadConversionMap
    )
    {
        var orderRows = new List<object[]>();
        var orderInfos = new List<OrderInfo>();

        foreach (var lead in leads)
        {
            if (!leadConversionMap.TryGetValue(lead.Id, out var conversionDate))
            {
                continue;
            }

            var orderCreatedAt = faker.Date.Between(conversionDate, conversionDate.AddDays(3));
            var itemCount = faker.Random.Int(1, 5);

            orderRows.Add([lead.Id, lead.SalesRepId, 0m, orderCreatedAt]);
            orderInfos.Add(new OrderInfo(lead.SalesRepId, itemCount));
        }

        var orderIds = BulkInsert(
            connection,
            transaction,
            "operations_Orders",
            ["LeadId", "SalesRepId", "TotalAmount", "CreatedAt"],
            orderRows
        );

        var orderItemRows = new List<object[]>();
        var orderTotals = new Dictionary<long, decimal>();

        for (var i = 0; i < orderIds.Count; i++)
        {
            var orderId = orderIds[i];
            var info = orderInfos[i];
            var productId = salesRepProductMap[info.SalesRepId];

            orderTotals[orderId] = 0m;

            for (var j = 0; j < info.ItemCount; j++)
            {
                var qty = faker.Random.Int(1, 10);
                var price = faker.Random.Decimal(50, 500);
                var discountPercent = faker.Random.Int(0, 30);

                orderItemRows.Add([orderId, productId, qty, price, discountPercent]);

                var gross = qty * price;
                var discountAmount = gross * discountPercent / 100m;
                var net = gross - discountAmount;

                orderTotals[orderId] += Math.Round(net, 2, MidpointRounding.AwayFromZero);
            }
        }

        BulkInsert(
            connection,
            transaction,
            "operations_OrderItems",
            ["OrderId", "ProductId", "Quantity", "UnitPrice", "DiscountPercent"],
            orderItemRows
        );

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
}
