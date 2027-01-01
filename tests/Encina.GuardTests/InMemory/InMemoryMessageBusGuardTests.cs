using Encina.InMemory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Encina.GuardTests.InMemory;

/// <summary>
/// Guard clause tests for the <see cref="InMemoryMessageBus"/> constructor.
/// </summary>
public sealed class InMemoryMessageBusGuardTests
{
    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Arrange
        var options = Options.Create(new EncinaInMemoryOptions());

        // Act
        var act = () => new InMemoryMessageBus(null!, options);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void Constructor_WithNullOptions_ThrowsArgumentNullException()
    {
        // Arrange
        ILogger<InMemoryMessageBus> logger = NullLogger<InMemoryMessageBus>.Instance;

        // Act
        var act = () => new InMemoryMessageBus(logger, null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }
}
