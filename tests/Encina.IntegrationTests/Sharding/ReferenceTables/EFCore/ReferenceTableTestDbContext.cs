using Microsoft.EntityFrameworkCore;

namespace Encina.IntegrationTests.Sharding.ReferenceTables.EFCore;

/// <summary>
/// Test <see cref="DbContext"/> that maps <see cref="CountryRef"/> to the "Country" table
/// created by the sharded SQL Server and PostgreSQL fixtures (columns Id, Code, Name).
/// </summary>
/// <remarks>
/// The same mapping serves both providers: SQL Server resolves the unquoted names, and PostgreSQL
/// resolves the quoted PascalCase names through the shard's <c>search_path</c> schema.
/// </remarks>
public sealed class ReferenceTableTestDbContext(DbContextOptions<ReferenceTableTestDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CountryRef>(entity =>
        {
            entity.ToTable("Country");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("Id");
            entity.Property(e => e.Code).HasColumnName("Code");
            entity.Property(e => e.Name).HasColumnName("Name");
        });
    }
}
