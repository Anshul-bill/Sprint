using Microsoft.EntityFrameworkCore;
using UCEMS.Core.Data;
using UCEMS.Core.Entities;

namespace UCEMS.Tests.Infrastructure;

/// <summary>
/// <see cref="ApplicationDbContext"/> running on SQLite so the suite needs no SQL Server.
/// </summary>
public class SqliteTestDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
{
    /// <summary>
    /// Applies the production model, then lets the app write <see cref="CourseBatch.RowVersion"/>
    /// because SQLite has no server-generated rowversion column.
    /// </summary>
    /// <param name="builder">The model builder.</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<CourseBatch>().Property(b => b.RowVersion).ValueGeneratedNever();
    }
}
