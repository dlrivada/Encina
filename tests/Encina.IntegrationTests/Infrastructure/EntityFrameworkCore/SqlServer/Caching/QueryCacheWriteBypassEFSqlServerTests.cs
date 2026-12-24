using Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.Caching;
using Encina.TestInfrastructure.Fixtures.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.SqlServer.Caching;

/// <summary>SQL Server: the query cache never answers a write (#5617).</summary>
[Trait("Category", "Integration")]
[Trait("Database", "SqlServer")]
[Collection("EFCore-SqlServer")]
public sealed class QueryCacheWriteBypassEFSqlServerTests(EFCoreSqlServerFixture fixture)
    : QueryCacheWriteBypassTestsBase
{
    protected override IEFCoreFixture Fixture => fixture;

    protected override void UseProvider(DbContextOptionsBuilder<WriteBypassDbContext> builder, string connectionString) =>
        builder.UseSqlServer(connectionString);
}
