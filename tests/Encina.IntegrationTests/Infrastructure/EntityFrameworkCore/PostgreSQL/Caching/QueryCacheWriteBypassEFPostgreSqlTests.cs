using Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.Caching;
using Encina.TestInfrastructure.Fixtures.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.PostgreSQL.Caching;

/// <summary>PostgreSQL: the query cache never answers a write (#5617).</summary>
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
[Collection("EFCore-PostgreSQL")]
public sealed class QueryCacheWriteBypassEFPostgreSqlTests(EFCorePostgreSqlFixture fixture)
    : QueryCacheWriteBypassTestsBase
{
    protected override IEFCoreFixture Fixture => fixture;

    protected override void UseProvider(DbContextOptionsBuilder<WriteBypassDbContext> builder, string connectionString) =>
        builder.UseNpgsql(connectionString);
}
