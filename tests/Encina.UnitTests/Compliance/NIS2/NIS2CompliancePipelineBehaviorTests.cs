#pragma warning disable CA2012 // Use ValueTasks correctly

using Encina;
using Encina.Compliance.NIS2;
using Encina.Compliance.NIS2.Abstractions;
using Encina.Compliance.NIS2.Model;
using Encina.Diagnostics;
using Encina.Security.Audit;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.NIS2;

/// <summary>
/// Unit tests for <see cref="NIS2CompliancePipelineBehavior{TRequest, TResponse}"/>.
/// Covers all enforcement modes, attribute combinations, and exception handling.
/// </summary>
public class NIS2CompliancePipelineBehaviorTests
{
    private readonly IMFAEnforcer _mfaEnforcer = Substitute.For<IMFAEnforcer>();
    private readonly ISupplyChainSecurityValidator _supplyChainValidator = Substitute.For<ISupplyChainSecurityValidator>();
    private readonly IServiceProvider _serviceProvider = Substitute.For<IServiceProvider>();

    public NIS2CompliancePipelineBehaviorTests()
    {
        // Default: MFA always succeeds
        _mfaEnforcer
            .RequireMFAAsync(Arg.Any<object>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        // Default: supply chain always valid
        _supplyChainValidator
            .ValidateSupplierForOperationAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, bool>(true));
    }

    private static RequestHandlerCallback<Unit> NextReturning(Unit value) =>
        () => ValueTask.FromResult(Right<EncinaError, Unit>(value));

    private static NIS2Options CreateOptions(NIS2EnforcementMode mode = NIS2EnforcementMode.Block) =>
        new() { EnforcementMode = mode, EnforceMFA = true };

    private NIS2CompliancePipelineBehavior<TRequest, Unit> CreateBehavior<TRequest>(NIS2Options options)
        where TRequest : IRequest<Unit> =>
        new(
            _mfaEnforcer,
            _supplyChainValidator,
            Options.Create(options),
            _serviceProvider,
            NullLogger<NIS2CompliancePipelineBehavior<TRequest, Unit>>.Instance);

    #region Disabled Mode

    [Fact]
    public async Task Handle_EnforcementDisabled_ShouldPassThrough()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Disabled);
        var behavior = CreateBehavior<MFARequiredRequest>(options);
        var request = new MFARequiredRequest();
        var next = NextReturning(Unit.Default);

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _mfaEnforcer
            .DidNotReceive()
            .RequireMFAAsync(Arg.Any<MFARequiredRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region No Attributes

    [Fact]
    public async Task Handle_NoAttributes_ShouldPassThrough()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Block);
        var behavior = CreateBehavior<PlainRequest>(options);
        var request = new PlainRequest();
        var next = NextReturning(Unit.Default);

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _mfaEnforcer
            .DidNotReceive()
            .RequireMFAAsync(Arg.Any<PlainRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>());
        await _supplyChainValidator
            .DidNotReceive()
            .ValidateSupplierForOperationAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region MFA Enforcement

    [Fact]
    public async Task Handle_RequireMFA_MFASuccess_ShouldPassThrough()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Block);
        var behavior = CreateBehavior<MFARequiredRequest>(options);
        var request = new MFARequiredRequest();
        var next = NextReturning(Unit.Default);

        _mfaEnforcer
            .RequireMFAAsync(Arg.Any<MFARequiredRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _mfaEnforcer
            .Received(1)
            .RequireMFAAsync(Arg.Any<MFARequiredRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RequireMFA_MFAFails_BlockMode_ShouldReturnError()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Block);
        var behavior = CreateBehavior<MFARequiredRequest>(options);
        var request = new MFARequiredRequest();
        var next = NextReturning(Unit.Default);

        var mfaError = NIS2Errors.MFARequired(nameof(MFARequiredRequest));
        _mfaEnforcer
            .RequireMFAAsync(Arg.Any<MFARequiredRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(mfaError));

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe(NIS2Errors.MFARequiredCode);
    }

    [Fact]
    public async Task Handle_RequireMFA_MFAFails_WarnMode_ShouldPassThrough()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Warn);
        var behavior = CreateBehavior<MFARequiredRequest>(options);
        var request = new MFARequiredRequest();
        var next = NextReturning(Unit.Default);

        var mfaError = NIS2Errors.MFARequired(nameof(MFARequiredRequest));
        _mfaEnforcer
            .RequireMFAAsync(Arg.Any<MFARequiredRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(mfaError));

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region Supply Chain

    [Fact]
    public async Task Handle_SupplyChainCheck_ValidSupplier_ShouldPassThrough()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Block);
        var behavior = CreateBehavior<SupplyChainRequest>(options);
        var request = new SupplyChainRequest();
        var next = NextReturning(Unit.Default);

        _supplyChainValidator
            .ValidateSupplierForOperationAsync("supplier-1", Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, bool>(true));

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _supplyChainValidator
            .Received(1)
            .ValidateSupplierForOperationAsync("supplier-1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SupplyChainCheck_RiskySupplier_BlockMode_ShouldReturnError()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Block);
        var behavior = CreateBehavior<SupplyChainRequest>(options);
        var request = new SupplyChainRequest();
        var next = NextReturning(Unit.Default);

        _supplyChainValidator
            .ValidateSupplierForOperationAsync("supplier-1", Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, bool>(false));

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe(NIS2Errors.SupplyChainBlockedCode);
        error.GetCategory().ShouldBe(ErrorCategory.Forbidden);
    }

    [Fact]
    public async Task Handle_SupplyChainCheck_RiskySupplier_BlockMode_AuditsTheDenialCode()
    {
        // Arrange
        var recorded = new TaskCompletionSource<OperationAuditEntry>(TaskCreationOptions.RunContinuationsAsynchronously);
        var behavior = CreateSupplyChainBehavior(
            NIS2EnforcementMode.Block, CreateStore(recorded, Right<EncinaError, Unit>(Unit.Default)), new SignalingLogger(0));
        _supplyChainValidator
            .ValidateSupplierForOperationAsync("supplier-1", Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, bool>(false));

        // Act
        await behavior.Handle(
            new SupplyChainRequest(), RequestContext.CreateForTest(), NextReturning(Unit.Default), CancellationToken.None);
        var entry = await recorded.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        ((string)entry.Metadata["nis2.action_taken"]!).ShouldContain(NIS2Errors.SupplyChainBlockedCode);
    }

    [Fact]
    public async Task Handle_SupplyChainCheck_UnregisteredSupplier_DefaultValidator_ReturnsSupplierNotFound()
    {
        // Arrange: the real default validator with no registered supplier
        var options = CreateOptions(NIS2EnforcementMode.Block);
        var behavior = new NIS2CompliancePipelineBehavior<SupplyChainRequest, Unit>(
            _mfaEnforcer,
            new DefaultSupplyChainSecurityValidator(Options.Create(options), TimeProvider.System),
            Options.Create(options),
            _serviceProvider,
            NullLogger<NIS2CompliancePipelineBehavior<SupplyChainRequest, Unit>>.Instance);

        // Act
        var result = await behavior.Handle(
            new SupplyChainRequest(), RequestContext.CreateForTest(), NextReturning(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe(NIS2Errors.SupplierNotFoundCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task Handle_SupplyChainCheck_RiskySupplier_WarnMode_ShouldPassThrough()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Warn);
        var behavior = CreateBehavior<SupplyChainRequest>(options);
        var request = new SupplyChainRequest();
        var next = NextReturning(Unit.Default);

        _supplyChainValidator
            .ValidateSupplierForOperationAsync("supplier-1", Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, bool>(false));

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_SupplyChainCheck_ValidatorError_BlockMode_ReturnsValidatorErrorAndDoesNotCallHandler()
    {
        // Arrange
        var recorded = new TaskCompletionSource<OperationAuditEntry>(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new SignalingLogger(0);
        var behavior = CreateSupplyChainBehavior(
            NIS2EnforcementMode.Block, CreateStore(recorded, Right<EncinaError, Unit>(Unit.Default)), logger);
        var storeError = EncinaErrors.Create("test.supplier_store_unavailable", "SENTINEL-SUPPLIER-MSG");
        _supplyChainValidator
            .ValidateSupplierForOperationAsync("supplier-1", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, bool>(storeError));
        var handlerCalled = false;
        RequestHandlerCallback<Unit> next = () =>
        {
            handlerCalled = true;
            return ValueTask.FromResult(Right<EncinaError, Unit>(Unit.Default));
        };

        // Act
        var result = await behavior.Handle(
            new SupplyChainRequest(), RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe("test.supplier_store_unavailable");
        error.ShouldBe(storeError);
        handlerCalled.ShouldBeFalse();
        var entry = await recorded.Task.WaitAsync(TimeSpan.FromSeconds(10));
        entry.Outcome.ShouldBe(AuditOutcome.Failure);
        entry.Metadata["nis2.checks_failed"].ShouldBe("SupplyChain:supplier-1");
        logger.Texts.ShouldContain(t => t.Contains("test.supplier_store_unavailable", StringComparison.Ordinal));
        logger.Texts.ShouldAllBe(t => !t.Contains("SENTINEL-SUPPLIER-MSG", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Handle_SupplyChainCheck_ValidatorError_WarnMode_PassesThroughAndLogsErrorCode()
    {
        // Arrange
        var recorded = new TaskCompletionSource<OperationAuditEntry>(TaskCreationOptions.RunContinuationsAsynchronously);
        var logger = new SignalingLogger(0);
        var behavior = CreateSupplyChainBehavior(
            NIS2EnforcementMode.Warn, CreateStore(recorded, Right<EncinaError, Unit>(Unit.Default)), logger);
        _supplyChainValidator
            .ValidateSupplierForOperationAsync("supplier-1", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, bool>(
                EncinaErrors.Create("test.supplier_store_unavailable", "SENTINEL-SUPPLIER-MSG")));

        // Act
        var result = await behavior.Handle(
            new SupplyChainRequest(), RequestContext.CreateForTest(), NextReturning(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        var entry = await recorded.Task.WaitAsync(TimeSpan.FromSeconds(10));
        entry.Outcome.ShouldBe(AuditOutcome.Failure);
        logger.Texts.ShouldContain(t => t.Contains("test.supplier_store_unavailable", StringComparison.Ordinal));
        logger.Texts.ShouldAllBe(t => !t.Contains("SENTINEL-SUPPLIER-MSG", StringComparison.Ordinal));
    }

    private NIS2CompliancePipelineBehavior<SupplyChainRequest, Unit> CreateSupplyChainBehavior(
        NIS2EnforcementMode mode,
        IOperationAuditStore store,
        SignalingLogger logger)
    {
        _serviceProvider.GetService(typeof(IOperationAuditStore)).Returns(store);
        return new(
            _mfaEnforcer,
            _supplyChainValidator,
            Options.Create(CreateOptions(mode)),
            _serviceProvider,
            logger);
    }

    #endregion

    #region NIS2 Critical

    [Fact]
    public async Task Handle_NIS2Critical_ShouldPassThrough()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Block);
        var behavior = CreateBehavior<CriticalRequest>(options);
        var request = new CriticalRequest();
        var next = NextReturning(Unit.Default);

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region Exception Handling

    [Fact]
    public async Task Handle_MFAThrows_BlockMode_ShouldReturnError()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Block);
        var behavior = CreateBehavior<MFARequiredRequest>(options);
        var request = new MFARequiredRequest();
        var next = NextReturning(Unit.Default);

        _mfaEnforcer
            .RequireMFAAsync(Arg.Any<MFARequiredRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("MFA service unavailable"));

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe(NIS2Errors.CheckFailedCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        error.Exception.Match(Some: ex => ex.ShouldBeOfType<InvalidOperationException>(), None: () => null!)
            .ShouldNotBeNull();
        error.Message.ShouldNotContain("MFA service unavailable");
    }

    [Fact]
    public async Task Handle_MFAThrows_WarnMode_ShouldPassThrough()
    {
        // Arrange
        var options = CreateOptions(NIS2EnforcementMode.Warn);
        var behavior = CreateBehavior<MFARequiredRequest>(options);
        var request = new MFARequiredRequest();
        var next = NextReturning(Unit.Default);

        _mfaEnforcer
            .RequireMFAAsync(Arg.Any<MFARequiredRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("MFA service unavailable"));

        // Act
        var result = await behavior.Handle(request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region Audit Recording

    private const int AuditFailedEventId = 9208;
    private const int AuditExceptionEventId = 9209;

    private NIS2CompliancePipelineBehavior<MFARequiredRequest, Unit> CreateAuditedBehavior(
        NIS2EnforcementMode mode,
        IOperationAuditStore? store,
        SignalingLogger logger)
    {
        _serviceProvider.GetService(typeof(IOperationAuditStore)).Returns(store);
        return new(
            _mfaEnforcer,
            _supplyChainValidator,
            Options.Create(CreateOptions(mode)),
            _serviceProvider,
            logger);
    }

    private static IOperationAuditStore CreateStore(
        TaskCompletionSource<OperationAuditEntry> recorded,
        Either<EncinaError, Unit> outcome)
    {
        var store = Substitute.For<IOperationAuditStore>();
        store.RecordAsync(Arg.Any<OperationAuditEntry>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                recorded.TrySetResult(call.Arg<OperationAuditEntry>());
                return ValueTask.FromResult(outcome);
            });
        return store;
    }

    [Fact]
    public async Task Handle_BlockedByMFA_WithAuditStore_RecordsFailureEntry()
    {
        // Arrange
        var recorded = new TaskCompletionSource<OperationAuditEntry>(TaskCreationOptions.RunContinuationsAsynchronously);
        var store = CreateStore(recorded, Right<EncinaError, Unit>(Unit.Default));
        var behavior = CreateAuditedBehavior(NIS2EnforcementMode.Block, store, new SignalingLogger(0));
        _mfaEnforcer
            .RequireMFAAsync(Arg.Any<MFARequiredRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Unit>(NIS2Errors.MFARequired(nameof(MFARequiredRequest))));

        // Act
        var result = await behavior.Handle(
            new MFARequiredRequest(), RequestContext.CreateForTest(), NextReturning(Unit.Default), CancellationToken.None);
        var entry = await recorded.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        result.IsLeft.ShouldBeTrue();
        entry.Action.ShouldBe("NIS2ComplianceCheck");
        entry.EntityType.ShouldBe(nameof(MFARequiredRequest));
        entry.Outcome.ShouldBe(AuditOutcome.Failure);
        entry.ErrorMessage.ShouldNotBeNull();
        entry.ErrorMessage.ShouldContain("Failed checks");
        entry.Metadata["nis2.enforcement_mode"].ShouldBe("Block");
        entry.Metadata["nis2.requires_mfa"].ShouldBe(true);
    }

    [Fact]
    public async Task Handle_Passed_WithAuditStore_RecordsSuccessEntry()
    {
        // Arrange
        var recorded = new TaskCompletionSource<OperationAuditEntry>(TaskCreationOptions.RunContinuationsAsynchronously);
        var store = CreateStore(recorded, Right<EncinaError, Unit>(Unit.Default));
        var behavior = CreateAuditedBehavior(NIS2EnforcementMode.Block, store, new SignalingLogger(0));

        // Act
        var result = await behavior.Handle(
            new MFARequiredRequest(), RequestContext.CreateForTest(), NextReturning(Unit.Default), CancellationToken.None);
        var entry = await recorded.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        result.IsRight.ShouldBeTrue();
        entry.Outcome.ShouldBe(AuditOutcome.Success);
        entry.ErrorMessage.ShouldBeNull();
        entry.Metadata["nis2.action_taken"].ShouldBe("Passed");
    }

    [Fact]
    public async Task Handle_AuditStoreReturnsError_LogsErrorCodeAndStillPasses()
    {
        // Arrange
        var recorded = new TaskCompletionSource<OperationAuditEntry>(TaskCreationOptions.RunContinuationsAsynchronously);
        var store = CreateStore(recorded, Left<EncinaError, Unit>(EncinaErrors.Create("test.audit_failed", "SENTINEL-AUDIT-MSG")));
        var logger = new SignalingLogger(AuditFailedEventId);
        var behavior = CreateAuditedBehavior(NIS2EnforcementMode.Block, store, logger);

        // Act
        var result = await behavior.Handle(
            new MFARequiredRequest(), RequestContext.CreateForTest(), NextReturning(Unit.Default), CancellationToken.None);
        await logger.Signal.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        result.IsRight.ShouldBeTrue();
        logger.Texts.ShouldAllBe(t => !t.Contains("SENTINEL-AUDIT-MSG", StringComparison.Ordinal));
        logger.Texts.ShouldContain(t => t.Contains("test.audit_failed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Handle_AuditStoreThrows_LogsRedactedExceptionAndStillPasses()
    {
        // Arrange
        var store = Substitute.For<IOperationAuditStore>();
        store.RecordAsync(Arg.Any<OperationAuditEntry>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, Unit>>>(_ => throw new InvalidOperationException("SENTINEL-THROW-MSG"));
        var logger = new SignalingLogger(AuditExceptionEventId);
        var behavior = CreateAuditedBehavior(NIS2EnforcementMode.Block, store, logger);

        // Act
        var result = await behavior.Handle(
            new MFARequiredRequest(), RequestContext.CreateForTest(), NextReturning(Unit.Default), CancellationToken.None);
        await logger.Signal.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        result.IsRight.ShouldBeTrue();
        logger.Exceptions.ShouldAllBe(e => e is RedactedException);
        logger.Texts.ShouldAllBe(t => !t.Contains("SENTINEL-THROW-MSG", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Handle_MFAThrows_BlockMode_WithAuditStore_RecordsBlockedEntry()
    {
        // Arrange
        var recorded = new TaskCompletionSource<OperationAuditEntry>(TaskCreationOptions.RunContinuationsAsynchronously);
        var store = CreateStore(recorded, Right<EncinaError, Unit>(Unit.Default));
        var behavior = CreateAuditedBehavior(NIS2EnforcementMode.Block, store, new SignalingLogger(0));
        _mfaEnforcer
            .RequireMFAAsync(Arg.Any<MFARequiredRequest>(), Arg.Any<IRequestContext>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("MFA service unavailable"));

        // Act
        var result = await behavior.Handle(
            new MFARequiredRequest(), RequestContext.CreateForTest(), NextReturning(Unit.Default), CancellationToken.None);
        var entry = await recorded.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((string)entry.Metadata["nis2.action_taken"]!).ShouldStartWith("Blocked: Compliance check exception");
    }

    /// <summary>Logger that records texts and exceptions and signals when a given EventId is logged.</summary>
    private sealed class SignalingLogger(int signalEventId) :
        ILogger<NIS2CompliancePipelineBehavior<MFARequiredRequest, Unit>>,
        ILogger<NIS2CompliancePipelineBehavior<SupplyChainRequest, Unit>>
    {
        private readonly object _gate = new();
        private readonly List<string> _texts = [];
        private readonly List<Exception> _exceptions = [];

        public TaskCompletionSource Signal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public IReadOnlyList<string> Texts { get { lock (_gate) { return [.. _texts]; } } }

        public IReadOnlyList<Exception> Exceptions { get { lock (_gate) { return [.. _exceptions]; } } }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (_gate)
            {
                _texts.Add(formatter(state, exception));
                if (exception is not null)
                {
                    _exceptions.Add(exception);
                }
            }

            if (eventId.Id == signalEventId)
            {
                Signal.TrySetResult();
            }
        }
    }

    #endregion

    #region Test Request Types

    /// <summary>No NIS2 attributes — plain request.</summary>
    public sealed record PlainRequest : ICommand<Unit>;

    /// <summary>Has <see cref="RequireMFAAttribute"/>.</summary>
    [RequireMFA]
    public sealed record MFARequiredRequest : ICommand<Unit>;

    /// <summary>Has <see cref="NIS2CriticalAttribute"/>.</summary>
    [NIS2Critical(Description = "Critical test operation")]
    public sealed record CriticalRequest : ICommand<Unit>;

    /// <summary>Has <see cref="NIS2SupplyChainCheckAttribute"/>.</summary>
    [NIS2SupplyChainCheck("supplier-1")]
    public sealed record SupplyChainRequest : ICommand<Unit>;

    /// <summary>Has all NIS2 attributes combined.</summary>
    [NIS2Critical]
    [RequireMFA]
    [NIS2SupplyChainCheck("supplier-1")]
    public sealed record FullyDecoratedRequest : ICommand<Unit>;

    #endregion
}
