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

    private const string Password = "$2a$11$T.iSlkK2ZfG7cuoUD8/nW.qywz5jGWjWEs4a/WHkfdvev2QTAvdHK"; // Admin123!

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

        using var tx = conn.BeginTransaction();
        try
        {
            Console.WriteLine("Seeding SalesPlatform Data...");

            InsertAdmin(conn, tx);
            var managerIds = InsertManagers(conn, tx);
            var salesRepIds = InsertSalesReps(conn, tx, faker, managerIds);
            var productIds = InsertProducts(conn, tx, faker);
            var companyIds = InsertCompanies(conn, tx, faker);
            var contactIds = InsertContacts(conn, tx, faker, companyIds, salesRepIds);
            var leadIds = InsertLeads(conn, tx, faker, contactIds, salesRepIds);
            InsertFollowUps(conn, tx, faker, leadIds, salesRepIds);
            InsertOrders(conn, tx, faker, leadIds, salesRepIds, productIds);

            tx.Commit();

            Console.WriteLine("DONE.");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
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

            var cmd = new MySqlCommand();
            cmd.Connection = conn;
            cmd.Transaction = tx;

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

    private static T RandomFrom<T>(IReadOnlyList<T> list, Faker faker)
    {
        if (list == null || list.Count == 0)
        {
            throw new ArgumentException("List cannot be empty");
        }

        return list[faker.Random.Int(0, list.Count - 1)];
    }

    private static void InsertAdmin(MySqlConnection conn, MySqlTransaction tx)
    {
        using var cmd = new MySqlCommand(
            """
            INSERT INTO operations_Employees (Name, Email, PasswordHash, Role)
            VALUES ('Super Admin', 'admin@company.com', @pwd, 2);
            SELECT LAST_INSERT_ID();
            """,
            conn,
            tx
        );

        cmd.Parameters.AddWithValue("@pwd", Password);
        cmd.ExecuteScalar();
    }

    private static List<long> InsertManagers(MySqlConnection conn, MySqlTransaction tx)
    {
        var rows = new List<object[]>();

        for (var i = 1; i <= ManagersCount; i++)
        {
            rows.Add([$"Manager {i}", $"manager{i}@company.com", Password, 1]);
        }

        return BulkInsert(
            conn,
            tx,
            "operations_Employees",
            ["Name", "Email", "PasswordHash", "Role"],
            rows
        );
    }

    private static List<long> InsertSalesReps(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<long> managerIds
    )
    {
        var rows = new List<object[]>();

        for (var i = 0; i < SalesRepsCount; i++)
        {
            rows.Add([
                f.Name.FullName(),
                $"rep{i}@seed.com",
                Password,
                0,
                RandomFrom(managerIds, f),
            ]);
        }

        return BulkInsert(
            conn,
            tx,
            "operations_Employees",
            ["Name", "Email", "PasswordHash", "Role", "ManagerId"],
            rows
        );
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

    static List<long> InsertContacts(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<long> companyIds,
        List<long> reps
    )
    {
        var rows = new List<object[]>();

        for (var i = 0; i < ContactsCount; i++)
        {
            rows.Add([
                RandomFrom(companyIds, f),
                f.Name.FullName(),
                $"contact{i}@seed.com", // UNIQUE
                f.Phone.PhoneNumber(),
                RandomFrom(reps, f),
            ]);
        }

        return BulkInsert(
            conn,
            tx,
            "sales_Contacts",
            ["CompanyId", "Name", "Email", "Phone", "CreatedBy"],
            rows
        );
    }

    private static List<long> InsertLeads(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<long> contactIds,
        List<long> reps
    )
    {
        var rows = new List<object[]>();

        // enforce 1 active lead per contact
        var activeUsed = new HashSet<long>();

        for (var i = 0; i < LeadsCount; i++)
        {
            var contactId = RandomFrom(contactIds, f);

            int status;

            if (!activeUsed.Contains(contactId) && f.Random.Bool(0.4f))
            {
                status = f.Random.Bool() ? 1 : 2; // active
                activeUsed.Add(contactId);
            }
            else
            {
                status = f.Random.Bool() ? 3 : 4; // inactive
            }

            rows.Add([contactId, RandomFrom(reps, f), status]);
        }

        return BulkInsert(conn, tx, "sales_Leads", ["ContactId", "SalesRepId", "Status"], rows);
    }

    private static void InsertFollowUps(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<long> leads,
        List<long> reps
    )
    {
        var rows = new List<object[]>();

        foreach (var lead in leads)
        {
            var count = f.Random.Int(0, 3);

            for (var i = 0; i < count; i++)
            {
                rows.Add([lead, RandomFrom(reps, f), f.Date.Future(), f.Lorem.Sentence()]);
            }
        }

        BulkInsert(conn, tx, "sales_FollowUps", ["LeadId", "AssignedTo", "DueAt", "Notes"], rows);
    }

    private static void InsertOrders(
        MySqlConnection conn,
        MySqlTransaction tx,
        Faker f,
        List<long> leads,
        List<long> reps,
        List<long> products
    )
    {
        var orderRows = new List<object[]>();
        var orderMeta = new List<(long leadId, long repId, int items)>();

        foreach (var lead in leads)
        {
            if (!f.Random.Bool(0.5f))
            {
                continue;
            }

            var rep = RandomFrom(reps, f);
            var items = f.Random.Int(1, 5);

            orderRows.Add([lead, rep, 0m]);

            orderMeta.Add((lead, rep, items));
        }

        var orderIds = BulkInsert(
            conn,
            tx,
            "operations_Orders",
            ["LeadId", "SalesRepId", "TotalAmount"],
            orderRows
        );

        var itemRows = new List<object[]>();
        var totals = new Dictionary<long, decimal>();

        for (var i = 0; i < orderIds.Count; i++)
        {
            var orderId = orderIds[i];
            totals[orderId] = 0;

            for (var j = 0; j < orderMeta[i].items; j++)
            {
                var qty = f.Random.Int(1, 10);
                var price = f.Random.Decimal(50, 500);

                itemRows.Add([orderId, RandomFrom(products, f), qty, price]);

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
            var cmd = new MySqlCommand();
            cmd.Connection = conn;
            cmd.Transaction = tx;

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
