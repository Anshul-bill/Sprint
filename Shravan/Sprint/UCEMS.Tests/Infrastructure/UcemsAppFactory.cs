using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UCEMS.Core.Data;

namespace UCEMS.Tests.Infrastructure;

/// <summary>
/// Boots the real UCEMS web app (middleware, Identity, controllers, seeding) in memory
/// against a throwaway SQLite database file. Each test class gets its own instance and database.
/// </summary>
public class UcemsAppFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@university.edu";
    public const string AdminPassword = "Admin@12345";
    public const string StudentPassword = "Student@123";

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"ucems-tests-{Guid.NewGuid():N}.db");

    public UcemsAppFactory()
    {
        DbOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite($"Data Source={_dbPath};Pooling=False")
            .Options;

        using (var db = new SqliteTestDbContext(DbOptions))
            db.Database.EnsureCreated();

        // Auth cookies are Secure-only, so the client must talk HTTPS.
        ClientOptions.BaseAddress = new Uri("https://localhost");
        ClientOptions.AllowAutoRedirect = false;
    }

    /// <summary>
    /// Options for opening extra contexts on the test database, e.g. for arranging or asserting data.
    /// </summary>
    public DbContextOptions<ApplicationDbContext> DbOptions { get; }

    /// <summary>
    /// Opens a new context on the test database. The caller disposes it.
    /// Starts the app first so startup seeding runs before any test data is written.
    /// </summary>
    public ApplicationDbContext CreateDbContext()
    {
        _ = Services;
        return new SqliteTestDbContext(DbOptions);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("SeedAdmin:Email", AdminEmail);
        builder.UseSetting("SeedAdmin:Password", AdminPassword);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ApplicationDbContext>();
            services.AddScoped<ApplicationDbContext>(_ => new SqliteTestDbContext(DbOptions));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_dbPath))
            File.Delete(_dbPath);
    }
}
