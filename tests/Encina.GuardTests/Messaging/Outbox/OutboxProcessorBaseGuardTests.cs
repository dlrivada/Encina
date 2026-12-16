using Encina.Messaging.Outbox;
using Microsoft.Extensions.Time.Testing;
using Shouldly;

namespace Encina.GuardTests.Messaging.Outbox;

/// <summary>
/// Guard clause tests for the <see cref="OutboxProcessorBase"/> constructor: the three null checks,
/// the cross-property option validation and the optional time provider.
/// </summary>
public sealed class OutboxProcessorBaseGuardTests
{
    private readonly IServiceProvider _serviceProvider = Substitute.For<IServiceProvider>();
    private readonly ILogger _logger = NullLogger.Instance;

    [Fact]
    public void Constructor_NullServiceProvider_ThrowsArgumentNullException()
    {
        var act = () => new TestProcessor(null!, _logger, new OutboxOptions());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new TestProcessor(_serviceProvider, null!, new OutboxOptions());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new TestProcessor(_serviceProvider, _logger, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_MaxRetryDelayBelowBaseRetryDelay_ThrowsArgumentExceptionNamingOptions()
    {
        var options = new OutboxOptions
        {
            BaseRetryDelay = TimeSpan.FromMinutes(10),
            MaxRetryDelay = TimeSpan.FromMinutes(1)
        };

        var act = () => new TestProcessor(_serviceProvider, _logger, options);

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullTimeProvider_FallsBackToSystemTimeProvider()
    {
        var processor = new TestProcessor(_serviceProvider, _logger, new OutboxOptions(), timeProvider: null);

        processor.ExposedTimeProvider.ShouldBeSameAs(TimeProvider.System);
    }

    [Fact]
    public void Constructor_ExplicitTimeProvider_IsUsed()
    {
        var timeProvider = new FakeTimeProvider();

        var processor = new TestProcessor(_serviceProvider, _logger, new OutboxOptions(), timeProvider);

        processor.ExposedTimeProvider.ShouldBeSameAs(timeProvider);
    }

    private sealed class TestProcessor : OutboxProcessorBase
    {
        public TestProcessor(
            IServiceProvider serviceProvider,
            ILogger logger,
            OutboxOptions options,
            TimeProvider? timeProvider = null)
            : base(serviceProvider, logger, options, timeProvider)
        {
        }

        public TimeProvider ExposedTimeProvider => TimeProvider;
    }
}
