using Encina.Caching;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Compliance.DataResidency.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

namespace Encina.GuardTests.Compliance.DataResidency;

/// <summary>
/// Guard tests for <see cref="DefaultResidencyPolicyService"/> verifying constructor null checks.
/// </summary>
public class DefaultResidencyPolicyServiceGuardTests
{
    private readonly IAggregateRepository<ResidencyPolicyAggregate> _repository =
        Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>();

    private readonly IReadModelRepository<ResidencyPolicyReadModel> _readModelRepository =
        Substitute.For<IReadModelRepository<ResidencyPolicyReadModel>>();

    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly TimeProvider _timeProvider = TimeProvider.System;
    private readonly IRequestContextAccessor _accessor = Substitute.For<IRequestContextAccessor>();
    private readonly IOptions<DataResidencyOptions> _options = Options.Create(new DataResidencyOptions());

    private DefaultResidencyPolicyService Create(
        IAggregateRepository<ResidencyPolicyAggregate>? repository = null,
        IReadModelRepository<ResidencyPolicyReadModel>? readModelRepository = null,
        ICacheProvider? cache = null,
        TimeProvider? timeProvider = null,
        IRequestContextAccessor? accessor = null,
        IOptions<DataResidencyOptions>? options = null,
        Microsoft.Extensions.Logging.ILogger<DefaultResidencyPolicyService>? logger = null) =>
        new(
            repository ?? _repository,
            readModelRepository ?? _readModelRepository,
            cache ?? _cache,
            timeProvider ?? _timeProvider,
            accessor ?? _accessor,
            options ?? _options,
            logger ?? NullLogger<DefaultResidencyPolicyService>.Instance);

    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() => new DefaultResidencyPolicyService(
            null!, _readModelRepository, _cache, _timeProvider, _accessor, _options,
            NullLogger<DefaultResidencyPolicyService>.Instance)).ParamName.ShouldBe("repository");

    [Fact]
    public void Constructor_NullReadModelRepository_ThrowsArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() => new DefaultResidencyPolicyService(
            _repository, null!, _cache, _timeProvider, _accessor, _options,
            NullLogger<DefaultResidencyPolicyService>.Instance)).ParamName.ShouldBe("readModelRepository");

    [Fact]
    public void Constructor_NullCache_ThrowsArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() => new DefaultResidencyPolicyService(
            _repository, _readModelRepository, null!, _timeProvider, _accessor, _options,
            NullLogger<DefaultResidencyPolicyService>.Instance)).ParamName.ShouldBe("cache");

    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() => new DefaultResidencyPolicyService(
            _repository, _readModelRepository, _cache, null!, _accessor, _options,
            NullLogger<DefaultResidencyPolicyService>.Instance)).ParamName.ShouldBe("timeProvider");

    [Fact]
    public void Constructor_NullRequestContextAccessor_ThrowsArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() => new DefaultResidencyPolicyService(
            _repository, _readModelRepository, _cache, _timeProvider, null!, _options,
            NullLogger<DefaultResidencyPolicyService>.Instance)).ParamName.ShouldBe("requestContextAccessor");

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() => new DefaultResidencyPolicyService(
            _repository, _readModelRepository, _cache, _timeProvider, _accessor, null!,
            NullLogger<DefaultResidencyPolicyService>.Instance)).ParamName.ShouldBe("options");

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() => new DefaultResidencyPolicyService(
            _repository, _readModelRepository, _cache, _timeProvider, _accessor, _options,
            null!)).ParamName.ShouldBe("logger");

    [Fact]
    public void Constructor_NullTenantProvider_IsAccepted() =>
        Create().ShouldNotBeNull();

    [Fact]
    public void Constructor_WithTenantProvider_IsAccepted() =>
        new DefaultResidencyPolicyService(
            _repository, _readModelRepository, _cache, _timeProvider, _accessor, _options,
            NullLogger<DefaultResidencyPolicyService>.Instance,
            Substitute.For<ITenantProvider>()).ShouldNotBeNull();
}
