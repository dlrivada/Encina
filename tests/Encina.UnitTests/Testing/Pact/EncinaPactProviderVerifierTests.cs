using Encina.Testing.Pact;
using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

namespace Encina.UnitTests.Testing.Pact;

public sealed class EncinaPactProviderVerifierTests : IDisposable
{
    private readonly string _testPactDir;
    private readonly IEncina _mockEncina;
    private readonly IServiceProvider _serviceProvider;
    private readonly EncinaPactProviderVerifier _sut;

    public EncinaPactProviderVerifierTests()
    {
        _testPactDir = Path.Combine(Path.GetTempPath(), $"pact-verifier-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testPactDir);

        _mockEncina = Substitute.For<IEncina>();
        var services = new ServiceCollection();
        _serviceProvider = services.BuildServiceProvider();
        _sut = new EncinaPactProviderVerifier(_mockEncina, _serviceProvider);
    }

    public void Dispose()
    {
        _sut.Dispose();
        if (Directory.Exists(_testPactDir))
        {
            Directory.Delete(_testPactDir, true);
        }
    }

    [Fact]
    public void Constructor_EncinaOnly_DoesNotThrow()
    {
        // Act
        using var verifier = new EncinaPactProviderVerifier(_mockEncina);

        // Assert
        verifier.ShouldNotBeNull();
    }

    [Fact]
    public void WithProviderName_SetsProviderName()
    {
        // Act
        var result = _sut.WithProviderName("TestProvider");

        // Assert
        result.ShouldBeSameAs(_sut);
        _sut.ProviderName.ShouldBe("TestProvider");
    }

    [Fact]
    public void WithProviderState_AsyncAction_ReturnsBuilder()
    {
        // Act
        var result = _sut.WithProviderState("state name", () => Task.CompletedTask);

        // Assert
        result.ShouldBeSameAs(_sut);
    }

    [Fact]
    public void WithProviderState_WithParams_ReturnsBuilder()
    {
        // Act
        var result = _sut.WithProviderState("state with params", (IDictionary<string, object> _) => Task.CompletedTask);

        // Assert
        result.ShouldBeSameAs(_sut);
    }

    [Fact]
    public void WithProviderState_SyncAction_ReturnsBuilder()
    {
        // Act
        var result = _sut.WithProviderState("sync state", () => { });

        // Assert
        result.ShouldBeSameAs(_sut);
    }

    [Fact]
    public void Dispose_CanBeCalledMultipleTimes()
    {
        // Act & Assert - should not throw
        var exception = Record.Exception(() =>
        {
            _sut.Dispose();
            _sut.Dispose();
        });
        Assert.Null(exception);
    }

    [Fact]
    public void FluentChaining_Works()
    {
        // Act
        var result = _sut
            .WithProviderName("TestProvider")
            .WithProviderState("state1", () => Task.CompletedTask)
            .WithProviderState("state2", () => { })
            .WithProviderState("state3", (IDictionary<string, object> _) => Task.CompletedTask);

        // Assert
        result.ShouldBeSameAs(_sut);
        result.ProviderName.ShouldBe("TestProvider");
    }
}
