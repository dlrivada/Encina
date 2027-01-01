using Encina.Database;
using Encina.Polly.Predicates;

using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Infrastructure.Polly;

/// <summary>
/// Guard clause tests for <see cref="DatabaseCircuitBreakerPipelineBehavior{TRequest, TResponse}"/>
/// and the <c>AddEncinaPolly</c> registration methods. Verifies null argument validation and the
/// parameter name each check reports.
/// </summary>
public class DatabaseCircuitBreakerGuardsTests
{
    private static NullLogger<DatabaseCircuitBreakerPipelineBehavior<TestDatabaseRequest, string>> CreateLogger()
        => NullLogger<DatabaseCircuitBreakerPipelineBehavior<TestDatabaseRequest, string>>.Instance;

    [Fact]
    public void Constructor_NullHealthMonitor_ThrowsArgumentNullException()
    {
        // Act & Assert
        var act = () => new DatabaseCircuitBreakerPipelineBehavior<TestDatabaseRequest, string>(
            null!,
            new DatabaseCircuitBreakerOptions(),
            new DatabaseTransientErrorPredicate(new DatabaseCircuitBreakerOptions()),
            CreateLogger());
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("healthMonitor");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        // Act & Assert
        var act = () => new DatabaseCircuitBreakerPipelineBehavior<TestDatabaseRequest, string>(
            Substitute.For<IDatabaseHealthMonitor>(),
            null!,
            new DatabaseTransientErrorPredicate(new DatabaseCircuitBreakerOptions()),
            CreateLogger());
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullPredicate_ThrowsArgumentNullException()
    {
        // Act & Assert
        var act = () => new DatabaseCircuitBreakerPipelineBehavior<TestDatabaseRequest, string>(
            Substitute.For<IDatabaseHealthMonitor>(),
            new DatabaseCircuitBreakerOptions(),
            null!,
            CreateLogger());
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("predicate");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        var act = () => new DatabaseCircuitBreakerPipelineBehavior<TestDatabaseRequest, string>(
            Substitute.For<IDatabaseHealthMonitor>(),
            new DatabaseCircuitBreakerOptions(),
            new DatabaseTransientErrorPredicate(new DatabaseCircuitBreakerOptions()),
            null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("logger");
    }

    [Fact]
    public void AddEncinaPolly_NullServices_ThrowsArgumentNullException()
    {
        // Arrange
        IServiceCollection services = null!;

        // Act & Assert
        var act = () => services.AddEncinaPolly();
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaPolly_WithConfigureAction_NullServices_ThrowsArgumentNullException()
    {
        // Arrange
        IServiceCollection services = null!;

        // Act & Assert
        var act = () => services.AddEncinaPolly(options => { });
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaPolly_WithConfigureAction_NullConfigure_ThrowsArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act & Assert
        var act = () => services.AddEncinaPolly(null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("configure");
    }

    private sealed record TestDatabaseRequest : IRequest<string>;
}
