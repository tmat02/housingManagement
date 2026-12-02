using HousingManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HousingManagement.Data;

public static class DbSeeder
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        await db.Database.EnsureCreatedAsync();

        // Prosta migracja dla baz utworzonych wcześniej (nowe kolumny / tabele)
        var conn = db.Database.GetDbConnection();
        var wasClosed = conn.State != System.Data.ConnectionState.Open;
        if (wasClosed) await conn.OpenAsync();

        async Task<bool> ColumnExists(string table, string column)
        {
            using var c = conn.CreateCommand();
            c.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = '{column}'";
            return Convert.ToInt32(await c.ExecuteScalarAsync()) > 0;
        }
        async Task Exec(string sql)
        {
            using var c = conn.CreateCommand();
            c.CommandText = sql;
            await c.ExecuteNonQueryAsync();
        }

        if (!await ColumnExists("Users", "IsBlocked"))
            await Exec("ALTER TABLE Users ADD COLUMN IsBlocked INTEGER NOT NULL DEFAULT 0");

        await Exec("CREATE TABLE IF NOT EXISTS \"Workers\" (" +
                   "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_Workers\" PRIMARY KEY AUTOINCREMENT, " +
                   "\"FirstName\" TEXT NOT NULL, \"LastName\" TEXT NOT NULL)");

        if (!await ColumnExists("Incidents", "WorkerId"))
            await Exec("ALTER TABLE Incidents ADD COLUMN WorkerId INTEGER NULL REFERENCES Workers(Id) ON DELETE SET NULL");

        if (!await ColumnExists("Incidents", "Priority"))
            await Exec("ALTER TABLE Incidents ADD COLUMN Priority INTEGER NOT NULL DEFAULT 1");
        if (!await ColumnExists("Incidents", "PriorityIsAuto"))
            await Exec("ALTER TABLE Incidents ADD COLUMN PriorityIsAuto INTEGER NOT NULL DEFAULT 1");

        if (!await ColumnExists("Workers", "Specialization"))
            await Exec("ALTER TABLE Workers ADD COLUMN Specialization INTEGER NOT NULL DEFAULT 0");

        if (wasClosed) await conn.CloseAsync();

        if (!await db.Estates.AnyAsync())
        {
            var names = cfg.GetSection("Seed:Estates").Get<string[]>() ?? new[] { "Osiedle Główne" };
            db.Estates.AddRange(names.Select(n => new Estate { Name = n }));
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync(u => u.Role == Roles.Admin))
        {
            var email = (cfg["Seed:AdminEmail"] ?? "admin@osiedle.local").Trim().ToLowerInvariant();
            var password = cfg["Seed:AdminPassword"] ?? "Admin123!";
            var admin = new User
            {
                Email = email,
                FirstName = cfg["Seed:AdminFirstName"] ?? "Administrator",
                LastName = cfg["Seed:AdminLastName"] ?? "Systemu",
                Address = "Biuro administracji",
                Phone = "000000000",
                Role = Roles.Admin,
                IsApproved = true,
                EstateId = (await db.Estates.OrderBy(e => e.Id).FirstAsync()).Id
            };
            admin.PasswordHash = hasher.HashPassword(admin, password);
            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }
    }
}
