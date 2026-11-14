using Encina.Compliance.ProcessorAgreements;
using Encina.Compliance.ProcessorAgreements.Aggregates;
using Encina.Compliance.ProcessorAgreements.ReadModels;
using Encina.Compliance.ProcessorAgreements.Services;
using Encina.Marten;
using Encina.Marten.Projections;

namespace Encina.GuardTests.Compliance.ProcessorAgreements;

/// <summary>
/// Guard tests for <see cref="DefaultDPAService"/> to verify null parameter handling.
/// </summary>
public class DefaultDPAServiceGuardTests
{
    private readonly IAggregateRepository<DPAAggregate> _repository =
        Substitute.For<IAggregateRepository<DPAAggregate>>();

    private readonly IReadModelRepository<DPAReadModel> _readModelRepository =
        Substitute.For<IReadModelRepository<DPAReadModel>>();

    private readonly IAggregateRepository<ProcessorAggregate> _processorRepository =
        Substitute.For<IAggregateRepository<ProcessorAggregate>>();

    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly TimeProvider _timeProvider = TimeProvider.System;
    private readonly IOptions<ProcessorAgreementOptions> _options = Options.Create(new ProcessorAgreementOptions());
    private readonly IRequestContextAccessor _requestContextAccessor = Substitute.For<IRequestContextAccessor>();

    private readonly ILogger<DefaultDPAService> _logger =
        NullLogger<DefaultDPAService>.Instance;

    #region Constructor Guards

    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            null!, _readModelRepository, _processorRepository, _cache, _timeProvider, _options, _requestContextAccessor, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("repository");
    }

    [Fact]
    public void Constructor_NullReadModelRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, null!, _processorRepository, _cache, _timeProvider, _options, _requestContextAccessor, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("readModelRepository");
    }

    [Fact]
    public void Constructor_NullProcessorRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, null!, _cache, _timeProvider, _options, _requestContextAccessor, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("processorRepository");
    }

    [Fact]
    public void Constructor_NullCache_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, null!, _timeProvider, _options, _requestContextAccessor, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("cache");
    }

    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, null!, _options, _requestContextAccessor, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("timeProvider");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, _timeProvider, null!, _requestContextAccessor, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullRequestContextAccessor_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, _timeProvider, _options, null!, _logger);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("requestContextAccessor");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DefaultDPAService(
            _repository, _readModelRepository, _processorRepository, _cache, _timeProvider, _options, _requestContextAccessor, null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("logger");
    }

    #endregion
}
