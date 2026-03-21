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

    private record OrderInfo(long RepId, int Items);

    public static void Main()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "SALESPLATFORM_DEFAULT_CONNECTION"
        );
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new Exception("Missing connection string");
        }

        using var conn = new MySqlConnection(connectionString);
        conn.Open();

        if (AlreadySeeded(conn))
        {
            Console.WriteLine("Already seeded.");
            return;
        }

        var faker = new Faker();
        var (start, end) = GetTimeWindow();

        using var tx = conn.BeginTransaction();
        try
        {
            Console.WriteLine("Seeding SalesPlatform Data...");

            var productIds = InsertProducts(conn, tx, faker);

            var adminId = InsertAdmin(conn, tx, faker, productIds, start, end);

            var managerIds = InsertManagers(conn, tx, faker, adminId, productIds, start, end);

            var (salesRepIds, repProductMap) = InsertSalesReps(
                conn,
                tx,
                faker,
                managerIds,
                productIds,
                start,
                end
            );

            var companyIds = InsertCompanies(conn, tx, faker);

            var contacts = InsertContacts(conn, tx, faker, companyIds, salesRepIds, start, end);

            var leads = InsertLeads(conn, tx, faker, contacts, salesRepIds, end);

            ApplyNoCallList(conn, tx, leads);

            UpdateContactLastContactedFromLeads(conn, tx, leads);

            var leadConversionMap = InsertFollowUps(conn, tx, faker, leads, salesRepIds);

            InsertOrders(conn, tx, faker, leads, repProductMap, leadConversionMap);

            tx.Commit();

            Console.WriteLine("DONE.");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private static (DateTime start, DateTime end) GetTimeWindow()
    {
        var end = DateTime.UtcNow;
        return (end.AddMonths(-6), end);
    }

    private static bool AlreadySeeded(MySqlConnection conn)
    {
        using var cmd = new MySqlCommand("SELECT COUNT(*) FROM operations_Employees;", conn);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    private static List<long> BulkInsert(
        MySqlConnection conn,
        MySqlTransaction tx,
        string table,
        string[] cols,
        List<object[]> rows,
        int batchSize = 500
    )
    {
        var ids = new List<long>();

        for (var i = 0; i < rows.Count; i += batchSize)
        {
            var batch = rows.Skip(i).Take(batchSize).ToList();

            var cmd = new MySqlCommand { Connection = conn, Transaction = tx };

            var valuesSql = new List<string>();
            var p = 0;

            foreach (var row in batch)
            {
                var ps = new List<string>();

                foreach (var val in row)
                {
                    var name = $"@p{p++}";
                    cmd.Parameters.AddWithValue(name, val);
                    ps.Add(name);
                }

                valuesSql.Add($"({string.Join(",", ps)})");
            }

            cmd.CommandText = $"""
                INSERT INTO {table} ({string.Join(",", cols)})
                VALUES {string.Join(",", valuesSql)};
                SELECT LAST_INSERT_ID();
                """;

            var firstId = Convert.ToInt64(cmd.ExecuteScalar());

            for (var j = 0; j < batch.Count; j++)
            {
                ids.Add(firstId + j);
            }
        }

        return ids;
    }

    private static T RandomFrom<T>(IReadOnlyList<T> list, Faker faker) =>
        list[faker.Random.Int(0, list.Count - 1)];

    private static long InsertAdmin(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<long> products,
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
            conn,
            tx
        );

        cmd.Parameters.AddWithValue("@pwd", Password);
        cmd.Parameters.AddWithValue("@product", RandomFrom(products, f));
        cmd.Parameters.AddWithValue("@created", f.Date.Between(start, end));

        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    private static List<long> InsertManagers(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        long adminId,
        List<long> products,
        DateTime start,
        DateTime end
    )
    {
        var rows = new List<object[]>();

        for (var i = 1; i <= ManagersCount; i++)
        {
            rows.Add([
                $"Manager {i}",
                $"manager{i}@company.com",
                Password,
                1,
                adminId,
                RandomFrom(products, f),
                f.Date.Between(start, end),
            ]);
        }

        return BulkInsert(
            conn,
            tx,
            "operations_Employees",
            ["Name", "Email", "PasswordHash", "Role", "ManagerId", "CurrentProductId", "CreatedAt"],
            rows
        );
    }

    private static (List<long>, Dictionary<long, long>) InsertSalesReps(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<long> managers,
        List<long> products,
        DateTime start,
        DateTime end
    )
    {
        var rows = new List<object[]>();
        var productMap = new List<long>();

        for (var i = 0; i < SalesRepsCount; i++)
        {
            var product = RandomFrom(products, f);
            productMap.Add(product);

            rows.Add([
                f.Name.FullName(),
                $"rep{i}@seed.com",
                Password,
                0,
                RandomFrom(managers, f),
                product,
                f.Date.Between(start, end),
            ]);
        }

        var ids = BulkInsert(
            conn,
            tx,
            "operations_Employees",
            ["Name", "Email", "PasswordHash", "Role", "ManagerId", "CurrentProductId", "CreatedAt"],
            rows
        );

        var map = new Dictionary<long, long>();
        for (var i = 0; i < ids.Count; i++)
        {
            map[ids[i]] = productMap[i];
        }

        return (ids, map);
    }

    private static List<long> InsertProducts(MySqlConnection conn, MySqlTransaction tx, Faker f)
    {
        var rows = new List<object[]>();

        for (var i = 1; i <= ProductsCount; i++)
        {
            rows.Add([$"Product {i}", f.Commerce.ProductDescription(), f.Random.Decimal(50, 1000)]);
        }

        return BulkInsert(conn, tx, "operations_Products", ["Name", "Description", "Price"], rows);
    }

    private static List<long> InsertCompanies(MySqlConnection conn, MySqlTransaction tx, Faker f)
    {
        var rows = new List<object[]>();

        for (var i = 0; i < CompaniesCount; i++)
        {
            rows.Add([f.Company.CompanyName() + $" {i}", f.Random.Int(0, 4)]);
        }

        return BulkInsert(conn, tx, "operations_Companies", ["Name", "Industry"], rows);
    }

    private static List<ContactRow> InsertContacts(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<long> companies,
        List<long> reps,
        DateTime start,
        DateTime end
    )
    {
        var rows = new List<object[]>();

        for (var i = 0; i < ContactsCount; i++)
        {
            var created = f.Date.Between(start, end);

            rows.Add([
                RandomFrom(companies, f),
                f.Name.FullName(),
                $"contact{i}@seed.com",
                f.Phone.PhoneNumber(),
                RandomFrom(reps, f),
                created,
            ]);
        }

        var ids = BulkInsert(
            conn,
            tx,
            "sales_Contacts",
            ["CompanyId", "Name", "Email", "Phone", "CreatedBy", "CreatedAt"],
            rows
        );

        return ids.Select((t, i) => new ContactRow(t, (DateTime)rows[i][5])).ToList();
    }

    private static List<LeadRow> InsertLeads(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<ContactRow> contacts,
        List<long> reps,
        DateTime end
    )
    {
        var rows = new List<object[]>();
        var active = new HashSet<long>();

        var temp = new List<(long contactId, long repId, int status, DateTime created)>();

        for (var i = 0; i < LeadsCount; i++)
        {
            var c = RandomFrom(contacts, f);
            var created = f.Date.Between(c.CreatedAt, end);

            int status;

            if (!active.Contains(c.Id) && f.Random.Bool(0.4f))
            {
                status = f.Random.Bool() ? 1 : 2;
                active.Add(c.Id);
            }
            else
            {
                status = f.Random.Bool() ? 3 : 1;
            }

            var rep = RandomFrom(reps, f);

            rows.Add([c.Id, rep, status, created]);
            temp.Add((c.Id, rep, status, created));
        }

        var ids = BulkInsert(
            conn,
            tx,
            "sales_Leads",
            ["ContactId", "SalesRepId", "Status", "CreatedAt"],
            rows
        );

        var result = new List<LeadRow>();

        for (var i = 0; i < ids.Count; i++)
        {
            var t = temp[i];
            result.Add(new LeadRow(ids[i], t.contactId, t.repId, t.status, t.created));
        }

        return result;
    }

    private static void ApplyNoCallList(
        MySqlConnection conn,
        MySqlTransaction tx,
        List<LeadRow> leads
    )
    {
        var rows = new List<object[]>();

        foreach (var l in leads.Where(x => x.Status == 1))
        {
            rows.Add([
                l.ContactId,
                DBNull.Value,
                "Auto",
                l.SalesRepId,
                l.CreatedAt,
                l.CreatedAt.AddDays(30),
            ]);
        }

        if (rows.Count == 0)
        {
            return;
        }

        foreach (var chunk in rows.Chunk(500))
        {
            var cmd = new MySqlCommand { Connection = conn, Transaction = tx };

            var values = new List<string>();
            var p = 0;

            foreach (var r in chunk)
            {
                var ps = new List<string>();

                foreach (var val in r)
                {
                    var name = $"@p{p++}";
                    cmd.Parameters.AddWithValue(name, val);
                    ps.Add(name);
                }

                values.Add($"({string.Join(",", ps)})");
            }

            cmd.CommandText = $"""
                    INSERT INTO sales_NoCallList
                    (ContactId,CompanyId,Reason,CreatedBy,CreatedAt,ExpiresAt)
                    VALUES {string.Join(",", values)}
                    ON DUPLICATE KEY UPDATE
                        ExpiresAt = VALUES(ExpiresAt),
                        CreatedAt = VALUES(CreatedAt),
                        CreatedBy = VALUES(CreatedBy);
                """;

            cmd.ExecuteNonQuery();
        }
    }

    private static void UpdateContactLastContactedFromLeads(
        MySqlConnection conn,
        MySqlTransaction tx,
        List<LeadRow> leads
    )
    {
        var map = leads
            .Where(l => l.Status == 1)
            .GroupBy(l => l.ContactId)
            .ToDictionary(g => g.Key, g => g.Max(x => x.CreatedAt));

        UpdateContactLastContacted(conn, tx, map);
    }

    private static void UpdateContactLastContacted(
        MySqlConnection conn,
        MySqlTransaction tx,
        Dictionary<long, DateTime> updates
    )
    {
        foreach (var chunk in updates.Chunk(500))
        {
            var cmd = new MySqlCommand { Connection = conn, Transaction = tx };

            var cases = new List<string>();
            var ids = new List<string>();
            var p = 0;

            foreach (var kv in chunk)
            {
                var id = $"@id{p}";
                var val = $"@val{p}";

                cmd.Parameters.AddWithValue(id, kv.Key);
                cmd.Parameters.AddWithValue(val, kv.Value);

                cases.Add($"WHEN Id = {id} THEN {val}");
                ids.Add(id);
                p++;
            }

            cmd.CommandText = $"""
                    UPDATE sales_Contacts
                    SET LastContactedOn = CASE {string.Join(" ", cases)} END
                    WHERE Id IN ({string.Join(",", ids)});
                """;

            cmd.ExecuteNonQuery();
        }
    }

    private static Dictionary<long, DateTime> InsertFollowUps(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<LeadRow> leads,
        List<long> reps
    )
    {
        var rows = new List<object[]>();
        var touchMap = new Dictionary<long, DateTime>();
        var leadConversionMap = new Dictionary<long, DateTime>();

        foreach (var l in leads)
        {
            var count = f.Random.Int(0, 3);

            for (var i = 0; i < count; i++)
            {
                var created = f.Date.Between(l.CreatedAt, DateTime.UtcNow);
                touchMap[l.ContactId] = created;

                DateTime? completedAt = null;

                // Only Contacted or Qualified leads can become Won
                if (l.Status is 1 or 2)
                {
                    if (!f.Random.Bool(0.3f)) // 30% chance this follow-up converts the lead
                    {
                        continue;
                    }

                    completedAt = created;
                    leadConversionMap[l.Id] = created;
                }

                rows.Add([
                    l.Id,
                    RandomFrom(reps, f),
                    created.AddDays(2),
                    f.Lorem.Sentence(),
                    completedAt.HasValue ? completedAt : DBNull.Value,
                    created,
                ]);
            }
        }

        BulkInsert(
            conn,
            tx,
            "sales_FollowUps",
            ["LeadId", "AssignedTo", "DueAt", "Notes", "CompletedAt", "CreatedAt"],
            rows
        );

        UpdateContactLastContacted(conn, tx, touchMap);

        if (!leadConversionMap.Any())
        {
            return leadConversionMap;
        }

        var cmd = new MySqlCommand(
            "UPDATE sales_Leads SET Status = 4 WHERE Id IN ("
                + string.Join(",", leadConversionMap.Keys)
                + ")",
            conn,
            tx
        );
        cmd.ExecuteNonQuery();

        return leadConversionMap;
    }

    private static void InsertOrders(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<LeadRow> leads,
        Dictionary<long, long> repProduct,
        Dictionary<long, DateTime> leadConversionMap
    )
    {
        var orderRows = new List<object[]>();
        var orderInfos = new List<OrderInfo>();

        foreach (var lead in leads)
        {
            // Only leads that converted (Won) and have at least one follow-up
            if (!leadConversionMap.TryGetValue(lead.Id, out var minCreated))
            {
                continue;
            }

            var created = f.Date.Between(minCreated, DateTime.UtcNow);
            var items = f.Random.Int(1, 5);

            orderRows.Add([lead.Id, lead.SalesRepId, 0m, created]);
            orderInfos.Add(new OrderInfo(lead.SalesRepId, items));
        }

        var orderIds = BulkInsert(
            conn,
            tx,
            "operations_Orders",
            ["LeadId", "SalesRepId", "TotalAmount", "CreatedAt"],
            orderRows
        );

        var itemRows = new List<object[]>();
        var totals = new Dictionary<long, decimal>();

        for (var i = 0; i < orderIds.Count; i++)
        {
            var orderId = orderIds[i];
            var info = orderInfos[i];
            var productId = repProduct[info.RepId];

            totals[orderId] = 0m;

            for (var j = 0; j < info.Items; j++)
            {
                var qty = f.Random.Int(1, 10);
                var price = f.Random.Decimal(50, 500);

                itemRows.Add([orderId, productId, qty, price]);
                totals[orderId] += qty * price;
            }
        }

        BulkInsert(
            conn,
            tx,
            "operations_OrderItems",
            ["OrderId", "ProductId", "Quantity", "UnitPrice"],
            itemRows
        );

        // batch update totals
        foreach (var chunk in totals.Chunk(500))
        {
            var cmd = new MySqlCommand { Connection = conn, Transaction = tx };

            var cases = new List<string>();
            var ids = new List<string>();
            var p = 0;

            foreach (var kv in chunk)
            {
                var idParam = $"@id{p}";
                var valParam = $"@val{p}";

                cmd.Parameters.AddWithValue(idParam, kv.Key);
                cmd.Parameters.AddWithValue(valParam, kv.Value);

                cases.Add($"WHEN Id = {idParam} THEN {valParam}");
                ids.Add(idParam);

                p++;
            }

            cmd.CommandText = $"""
                UPDATE operations_Orders
                SET TotalAmount = CASE {string.Join(" ", cases)} END
                WHERE Id IN ({string.Join(",", ids)});
                """;

            cmd.ExecuteNonQuery();
        }
    }
}
