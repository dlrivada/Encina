using Encina.Compliance.AIAct;
using Encina.Compliance.AIAct.Abstractions;
using Encina.Compliance.AIAct.Model;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.AIAct;

/// <summary>
/// Unit tests for <see cref="AIActCompliancePipelineBehavior{TRequest, TResponse}"/>.
/// </summary>
public class AIActCompliancePipelineBehaviorTests
{
    private readonly IAIActComplianceValidator _validator;

    public AIActCompliancePipelineBehaviorTests()
    {
        _validator = Substitute.For<IAIActComplianceValidator>();
    }

    // -- Disabled mode --

    [Fact]
    public async Task Handle_DisabledMode_ShouldPassthrough()
    {
        // Arrange
        var behavior = CreateHighRiskBehavior(opts => opts.EnforcementMode = AIActEnforcementMode.Disabled);

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    // -- No attributes (passthrough) --

    [Fact]
    public async Task Handle_NoAttributes_ShouldPassthrough()
    {
        // Arrange
        var behavior = CreateNoAttrBehavior();

        // Act
        var result = await behavior.Handle(
            new SampleNoAttributeRequest(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    // -- Prohibited use (blocked in Block and Warn mode) --

    [Fact]
    public async Task Handle_ProhibitedUse_BlockMode_ShouldReturnError()
    {
        // Arrange
        SetupValidator(prohibited: true, violations: ["Art. 5: Social scoring"]);
        var behavior = CreateHighRiskBehavior();

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_ProhibitedUse_WarnMode_ShouldStillBlock()
    {
        // Arrange — a prohibited practice is blocked in Warn mode as well as Block mode
        SetupValidator(prohibited: true, violations: ["Art. 5: Social scoring"]);
        var behavior = CreateHighRiskBehavior(opts => opts.EnforcementMode = AIActEnforcementMode.Warn);

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    // -- Human oversight gate, Art. 14 (#4685) --

    [Fact]
    public async Task Handle_OversightRequired_NoMechanism_BlockMode_ShouldRefuseAndNotCallHandler()
    {
        // Arrange
        SetupValidator(requiresOversight: true);
        var behavior = CreateHighRiskBehavior();
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        handlerCalls.ShouldBe(0);
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe(AIActErrors.HumanOversightNotConfiguredCode);
        error.GetCategory().ShouldBe(ErrorCategory.Forbidden);
        var details = error.GetDetails();
        details["requestType"].ShouldBe(typeof(SampleHighRiskRequest).FullName);
        details["systemId"].ShouldBe("test-system");
        details["requirement"].ShouldBe("article_14_human_oversight");
    }

    [Fact]
    public async Task Handle_OversightRequired_GateThrows_ShouldNotCallHandler()
    {
        // Arrange
        SetupValidator(requiresOversight: true);
        var gate = Substitute.For<IHumanOversightGate>();
#pragma warning disable CA2012 // NSubstitute internally manages ValueTask lifecycle
        gate.EnsureApprovedAsync(Arg.Any<HumanOversightGateContext>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, Unit>>>(_ => throw new InvalidOperationException("gate down"));
#pragma warning restore CA2012
        var behavior = CreateGatedBehavior(gate);
        var handlerCalls = 0;

        // Act
        var act = async () => await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<InvalidOperationException>(act);
        handlerCalls.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_OversightRequired_OptOut_ShouldCallHandlerAndLogWarning()
    {
        // Arrange
        SetupValidator(requiresOversight: true);
        var logger = new FakeLogger<AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit>>();
        var gate = Substitute.For<IHumanOversightGate>();
        var behavior = CreateGatedBehavior(gate, logger, o => o.AllowExecutionWithoutHumanOversight = true);
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        handlerCalls.ShouldBe(1);
        ShouldHaveWarnedOversightNotEnforced(logger);
        gate.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_OversightRequired_WarnMode_ShouldCallHandlerAndLogWarning()
    {
        // Arrange
        SetupValidator(requiresOversight: true);
        var logger = new FakeLogger<AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit>>();
        var behavior = CreateGatedBehavior(null, logger, o => o.EnforcementMode = AIActEnforcementMode.Warn);
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        handlerCalls.ShouldBe(1);
        ShouldHaveWarnedOversightNotEnforced(logger);
    }

    [Fact]
    public async Task Handle_OversightRequired_DisabledMode_ShouldCallHandlerWithoutGate()
    {
        // Arrange
        SetupValidator(requiresOversight: true);
        var gate = Substitute.For<IHumanOversightGate>();
        var behavior = CreateGatedBehavior(gate, configure: o => o.EnforcementMode = AIActEnforcementMode.Disabled);
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        handlerCalls.ShouldBe(1);
        gate.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_OversightRequired_ApprovingGate_ShouldCallHandlerWithRequestContext()
    {
        // Arrange
        SetupValidator(requiresOversight: true);
        HumanOversightGateContext? seen = null;
        var gate = CreateGate(Right<EncinaError, Unit>(Unit.Default), c => seen = c);
        var behavior = CreateGatedBehavior(gate);
        var request = new SampleHighRiskRequest();
        var context = RequestContext.CreateForTest();
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(request, context, CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        handlerCalls.ShouldBe(1);
        seen.ShouldNotBeNull();
        seen.Request.ShouldBeSameAs(request);
        seen.SystemId.ShouldBe("test-system");
        seen.RequestTypeName.ShouldBe(typeof(SampleHighRiskRequest).FullName);
        seen.CorrelationId.ShouldBe(context.CorrelationId);
    }

    [Fact]
    public async Task Handle_OversightRequired_DenyingGate_ShouldRefuseWithGateError()
    {
        // Arrange
        SetupValidator(requiresOversight: true);
        var denial = EncinaErrors.Create(
            code: "test.review_rejected", message: "Rejected", category: ErrorCategory.Forbidden);
        var behavior = CreateGatedBehavior(CreateGate(Left<EncinaError, Unit>(denial)));
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        handlerCalls.ShouldBe(0);
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe("test.review_rejected");
    }

    [Fact]
    public async Task Handle_TransparencyRequired_ShouldStayInformational()
    {
        // Arrange
        SetupValidator(requiresTransparency: true);
        var behavior = CreateHighRiskBehavior();
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        handlerCalls.ShouldBe(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddEncinaAIAct_BehaviorResolvesWithAndWithoutGate(bool registerGate)
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaAIAct(o => o.AutoRegisterFromAttributes = false);
        if (registerGate)
        {
            services.AddScoped(_ => CreateGate(Right<EncinaError, Unit>(Unit.Default)));
        }

        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();

        // Act
        var behaviors = scope.ServiceProvider.GetServices<IPipelineBehavior<SampleHighRiskRequest, Unit>>().ToList();

        // Assert
        behaviors.ShouldHaveSingleItem().ShouldBeOfType<AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit>>();
        (scope.ServiceProvider.GetService<IHumanOversightGate>() is not null).ShouldBe(registerGate);
    }

    // -- Violations in Block mode --

    [Fact]
    public async Task Handle_ViolationsInBlockMode_ShouldReturnError()
    {
        // Arrange
        SetupValidator(violations: ["Missing Art. 14 oversight documentation"]);
        var behavior = CreateHighRiskBehavior(opts => opts.EnforcementMode = AIActEnforcementMode.Block);

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    // -- Violations in Warn mode --

    [Fact]
    public async Task Handle_ViolationsInWarnMode_ShouldProceed()
    {
        // Arrange
        SetupValidator(violations: ["Minor transparency gap"]);
        var behavior = CreateHighRiskBehavior(opts => opts.EnforcementMode = AIActEnforcementMode.Warn);

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    // -- No violations --

    [Fact]
    public async Task Handle_Compliant_ShouldProceed()
    {
        // Arrange
        SetupValidator();
        var behavior = CreateHighRiskBehavior();

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    // -- Validator error --

    [Fact]
    public async Task Handle_ValidatorReturnsError_ShouldReturnError()
    {
        // Arrange
#pragma warning disable CA2012 // NSubstitute internally manages ValueTask lifecycle
        _validator.ValidateAsync(Arg.Any<SampleHighRiskRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, AIActComplianceResult>>(
                Left<EncinaError, AIActComplianceResult>(EncinaError.New("Validator crashed"))));
#pragma warning restore CA2012

        var behavior = CreateHighRiskBehavior();

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    // -- Null request --

    [Fact]
    public async Task Handle_NullRequest_ShouldThrowArgumentNullException()
    {
        // Arrange
        var behavior = CreateHighRiskBehavior();

        // Act
        var act = async () => await behavior.Handle(
            null!, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        (await Should.ThrowAsync<ArgumentNullException>(act))
            .ParamName.ShouldBe("request");
    }

    // -- Unregistered system with the real validator (#2388) --

    [Fact]
    public async Task Handle_UnregisteredSystem_BlockMode_ShouldDenyAndNotCallHandler()
    {
        // Arrange
        var behavior = CreateRealValidatorBehavior<SampleHighRiskRequest>(AIActEnforcementMode.Block, registered: false);
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe(AIActErrors.ComplianceValidationFailedCode);
        handlerCalls.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_UnregisteredSystem_WarnMode_ShouldCallHandler()
    {
        // Arrange
        var behavior = CreateRealValidatorBehavior<SampleHighRiskRequest>(AIActEnforcementMode.Warn, registered: false);
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        handlerCalls.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_UnregisteredSystem_DisabledMode_ShouldCallHandlerWithoutValidating()
    {
        // Arrange
        var behavior = CreateRealValidatorBehavior<SampleHighRiskRequest>(AIActEnforcementMode.Disabled, registered: false);
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        handlerCalls.ShouldBe(1);
        _registryForReal.DidNotReceiveWithAnyArgs().IsRegistered(default!);
    }

    [Fact]
    public async Task Handle_RegisteredSystem_BlockMode_ShouldGoThroughClassifierAndProceed()
    {
        // Arrange
        var behavior = CreateRealValidatorBehavior<SampleHighRiskWithIdRequest>(AIActEnforcementMode.Block, registered: true);
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new SampleHighRiskWithIdRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        handlerCalls.ShouldBe(1);
        await _classifierForReal.Received(1).EvaluateComplianceAsync("cv-screener", Arg.Any<CancellationToken>());
    }

    // -- Helpers --

    private readonly IAISystemRegistry _registryForReal = Substitute.For<IAISystemRegistry>();
    private readonly IAIActClassifier _classifierForReal = Substitute.For<IAIActClassifier>();

    [Fact]
    public async Task Handle_OversightAttributeWithoutSystemId_BlockMode_ShouldRefuseAndNotCallHandler()
    {
        // Arrange: the real validator resolves no system id, so its result does not ask for oversight
        var behavior = CreateRealValidatorBehavior<OversightOnlyRequest>(AIActEnforcementMode.Block, registered: false);
        var handlerCalls = 0;

        // Act
        var result = await behavior.Handle(
            new OversightOnlyRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        handlerCalls.ShouldBe(0);
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(AIActErrors.HumanOversightNotConfiguredCode);
    }

    [Fact]
    public async Task Handle_OversightRequired_GateReturningNeitherSide_ShouldNotCallHandler()
    {
        // Arrange
        SetupValidator(requiresOversight: true);
        var behavior = CreateGatedBehavior(CreateGate(default));
        var handlerCalls = 0;

        // Act
        var act = async () => await behavior.Handle(
            new SampleHighRiskRequest(), RequestContext.CreateForTest(), CountingNext(() => handlerCalls++), CancellationToken.None);

        // Assert
        await Should.ThrowAsync<Exception>(act);
        handlerCalls.ShouldBe(0);
    }

    [global::Encina.Compliance.AIAct.Attributes.RequireHumanOversight(Reason = "Needs review")]
    private sealed record OversightOnlyRequest : IRequest<Unit>;

    private static RequestHandlerCallback<Unit> CountingNext(Action onCall) =>
        () =>
        {
            onCall();
            return ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default);
        };

    private AIActCompliancePipelineBehavior<TRequest, Unit> CreateRealValidatorBehavior<TRequest>(
        AIActEnforcementMode mode, bool registered)
        where TRequest : IRequest<Unit>
    {
        _registryForReal.IsRegistered(Arg.Any<string>()).Returns(registered);

#pragma warning disable CA2012 // NSubstitute internally manages ValueTask lifecycle
        _classifierForReal.EvaluateComplianceAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => ValueTask.FromResult(Right<EncinaError, AIActComplianceResult>(new AIActComplianceResult
            {
                SystemId = call.Arg<string>(),
                RiskLevel = AIRiskLevel.LimitedRisk,
                IsProhibited = false,
                RequiresHumanOversight = false,
                RequiresTransparency = false,
                EvaluatedAtUtc = DateTimeOffset.UnixEpoch
            })));

        var enforcer = Substitute.For<IHumanOversightEnforcer>();
        enforcer.RequiresHumanReviewAsync(Arg.Any<object>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, bool>(false)));
#pragma warning restore CA2012

        var realValidator = new DefaultAIActComplianceValidator(
            _classifierForReal, _registryForReal, enforcer, TimeProvider.System);
        var options = new AIActOptions { EnforcementMode = mode };
        return new AIActCompliancePipelineBehavior<TRequest, Unit>(
            realValidator, Options.Create(options),
            new NullLogger<AIActCompliancePipelineBehavior<TRequest, Unit>>());
    }

    private static IHumanOversightGate CreateGate(
        Either<EncinaError, Unit> outcome, Action<HumanOversightGateContext>? onCall = null)
    {
        var gate = Substitute.For<IHumanOversightGate>();
#pragma warning disable CA2012 // NSubstitute internally manages ValueTask lifecycle
        gate.EnsureApprovedAsync(Arg.Any<HumanOversightGateContext>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                onCall?.Invoke(call.Arg<HumanOversightGateContext>());
                return ValueTask.FromResult(outcome);
            });
#pragma warning restore CA2012
        return gate;
    }

    private AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit> CreateGatedBehavior(
        IHumanOversightGate? gate,
        ILogger<AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit>>? logger = null,
        Action<AIActOptions>? configure = null)
    {
        var options = new AIActOptions();
        configure?.Invoke(options);
        return new AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit>(
            _validator, Options.Create(options),
            logger ?? new NullLogger<AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit>>(), gate);
    }

    private static void ShouldHaveWarnedOversightNotEnforced(
        FakeLogger<AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit>> logger) =>
        logger.Collector.GetSnapshot().ShouldContain(r =>
            r.Level == LogLevel.Warning
            && r.Id.Id == 9507
            && r.Message.Contains(AIActErrors.HumanOversightRequiredCode, StringComparison.Ordinal));

    private static RequestHandlerCallback<Unit> Next(Unit value) =>
        () => ValueTask.FromResult<Either<EncinaError, Unit>>(value);

    private void SetupValidator(
        bool prohibited = false,
        IReadOnlyList<string>? violations = null,
        AIRiskLevel riskLevel = AIRiskLevel.HighRisk,
        bool requiresOversight = false,
        bool requiresTransparency = false)
    {
        var complianceResult = new AIActComplianceResult
        {
            SystemId = "test-system",
            RiskLevel = riskLevel,
            IsProhibited = prohibited,
            RequiresHumanOversight = requiresOversight,
            RequiresTransparency = requiresTransparency,
            Violations = violations ?? [],
            EvaluatedAtUtc = DateTimeOffset.UtcNow
        };

#pragma warning disable CA2012 // NSubstitute internally manages ValueTask lifecycle
        _validator.ValidateAsync(Arg.Any<object>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, AIActComplianceResult>(complianceResult)));
#pragma warning restore CA2012
    }

    private AIActCompliancePipelineBehavior<SampleNoAttributeRequest, Unit> CreateNoAttrBehavior(
        Action<AIActOptions>? configure = null)
    {
        var options = new AIActOptions();
        configure?.Invoke(options);
        return new AIActCompliancePipelineBehavior<SampleNoAttributeRequest, Unit>(
            _validator, Options.Create(options),
            new NullLogger<AIActCompliancePipelineBehavior<SampleNoAttributeRequest, Unit>>());
    }

    private AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit> CreateHighRiskBehavior(
        Action<AIActOptions>? configure = null)
    {
        var options = new AIActOptions();
        configure?.Invoke(options);
        return new AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit>(
            _validator, Options.Create(options),
            new NullLogger<AIActCompliancePipelineBehavior<SampleHighRiskRequest, Unit>>());
    }
}
