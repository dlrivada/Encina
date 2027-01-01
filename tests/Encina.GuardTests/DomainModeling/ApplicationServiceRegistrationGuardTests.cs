using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for <see cref="ApplicationServiceRegistrationExtensions"/>.
/// </summary>
public class ApplicationServiceRegistrationGuardTests
{
    private sealed class TestApplicationService : IApplicationService
    {
    }

    [Fact]
    public void InfrastructureFailure_NullException_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ApplicationServiceError.InfrastructureFailure<TestApplicationService>("op", null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void AddApplicationService_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ApplicationServiceRegistrationExtensions.AddApplicationService<TestApplicationService>(null!))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddApplicationServicesFromAssembly_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ApplicationServiceRegistrationExtensions.AddApplicationServicesFromAssembly(
                    null!,
                    typeof(ApplicationServiceRegistrationGuardTests).Assembly))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddApplicationServicesFromAssembly_NullAssembly_Throws()
        => Should.Throw<ArgumentNullException>(
                () => new ServiceCollection().AddApplicationServicesFromAssembly(null!))
            .ParamName.ShouldBe("assembly");
}
