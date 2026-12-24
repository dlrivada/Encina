using Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.Caching;
using Encina.TestInfrastructure.Fixtures.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.MySQL.Caching;

/// <summary>
/// MySQL: the query cache never answers a write (#5617). The class is skipped until Pomelo supports EF Core 10.
/// </summary>
[Trait("Category", "Integration")]
[Trait("Database", "MySQL")]
[Collection("EFCore-MySQL")]
public sealed class QueryCacheWriteBypassEFMySqlTests(EFCoreMySqlFixture fixture)
    : QueryCacheWriteBypassTestsBase
{
    protected override IEFCoreFixture Fixture => fixture;

    protected override void UseProvider(DbContextOptionsBuilder<WriteBypassDbContext> builder, string connectionString) =>
        throw new NotSupportedException("No EF Core 10 provider for MySQL yet (Pomelo).");
}
