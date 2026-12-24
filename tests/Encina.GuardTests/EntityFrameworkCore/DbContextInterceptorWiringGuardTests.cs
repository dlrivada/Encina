using Encina.EntityFrameworkCore;
using Encina.EntityFrameworkCore.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Encina.GuardTests.EntityFrameworkCore;

/// <summary>
/// Argument tests for the internal <see cref="DbContextInterceptorWiring"/> helper that attaches the Encina
/// interceptors to a registered <see cref="DbContext"/> (#5612).
/// </summary>
public sealed class DbContextInterceptorWiringGuardTests
{
    private sealed class GuardDbContext(DbContextOptions<GuardDbContext> options) : DbContext(options);

    [Fact]
    public void Attach_NullServices_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(
            () => DbContextInterceptorWiring.Attach<GuardDbContext, AuditInterceptor>(null!, typeof(GuardDbContext)))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void Attach_NullServiceKey_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(
            () => DbContextInterceptorWiring.Attach<GuardDbContext, AuditInterceptor>(new ServiceCollection(), null!))
            .ParamName.ShouldBe("serviceKey");
    }

    [Fact]
    public void Attach_ValidServices_RegistersTheOptionsConfiguration()
    {
        var services = new ServiceCollection();

        DbContextInterceptorWiring.Attach<GuardDbContext, AuditInterceptor>(services, typeof(GuardDbContext));

        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IDbContextOptionsConfiguration<GuardDbContext>));
    }
}
