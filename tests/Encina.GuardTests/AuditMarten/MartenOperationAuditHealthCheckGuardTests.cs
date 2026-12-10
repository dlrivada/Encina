using Encina.Audit.Marten.Health;

namespace Encina.GuardTests.AuditMarten;

public class MartenOperationAuditHealthCheckGuardTests
{
    [Fact]
    public void Constructor_NullServiceProvider_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new MartenOperationAuditHealthCheck(null!));

        ex.ParamName.ShouldBe("serviceProvider");
    }
}
