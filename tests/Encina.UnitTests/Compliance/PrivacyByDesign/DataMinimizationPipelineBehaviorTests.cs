#pragma warning disable CA2012 // Use ValueTasks correctly

using Encina.Compliance.PrivacyByDesign;
using Encina.Compliance.PrivacyByDesign.Model;
using Encina.Modules.Isolation;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.PrivacyByDesign;

/// <summary>
/// Unit tests for <see cref="DataMinimizationPipelineBehavior{TRequest, TResponse}"/>.
/// </summary>
[Collection("ActivityListenerIsolation")]
public class DataMinimizationPipelineBehaviorTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly IPrivacyByDesignValidator _validator = Substitute.For<IPrivacyByDesignValidator>();
    private readonly FakeTimeProvider _timeProvider = new(FixedNow);
    private readonly IRequestContext _context = Substitute.For<IRequestContext>();
    private readonly IServiceProvider _serviceProvider = Substitute.For<IServiceProvider>();

    private DataMinimizationPipelineBehavior<TestPbDRequest, string> CreateSut(
        PrivacyByDesignOptions? options = null)
    {
        var opts = Options.Create(options ?? new PrivacyByDesignOptions());
        var logger = NullLogger<DataMinimizationPipelineBehavior<TestPbDRequest, string>>.Instance;
        return new DataMinimizationPipelineBehavior<TestPbDRequest, string>(
            _validator, opts, _timeProvider, logger, _serviceProvider);
    }

    private DataMinimizationPipelineBehavior<TestNoPbDRequest, string> CreateSutWithoutAttribute(
        PrivacyByDesignOptions? options = null)
    {
        var opts = Options.Create(options ?? new PrivacyByDesignOptions());
        var logger = NullLogger<DataMinimizationPipelineBehavior<TestNoPbDRequest, string>>.Instance;
        return new DataMinimizationPipelineBehavior<TestNoPbDRequest, string>(
            _validator, opts, _timeProvider, logger, _serviceProvider);
    }

    private static RequestHandlerCallback<string> SuccessNext()
        => () => ValueTask.FromResult<Either<EncinaError, string>>("handler-result");

    private static RequestHandlerCallback<string> FailNext()
        => () => throw new InvalidOperationException("nextStep should not be called");

    private void SetupCompliantValidation()
    {
        _validator.ValidateAsync(Arg.Any<TestPbDRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, PrivacyValidationResult>(new PrivacyValidationResult
            {
                RequestTypeName = nameof(TestPbDRequest),
                Violations = [],
                MinimizationReport = new MinimizationReport
                {
                    RequestTypeName = nameof(TestPbDRequest),
                    NecessaryFields = [new PrivacyFieldInfo("ProductId", null, true)],
                    UnnecessaryFields = [],
                    MinimizationScore = 1.0,
                    Recommendations = [],
                    AnalyzedAtUtc = FixedNow
                },
                ValidatedAtUtc = FixedNow
            }));
    }

    private void SetupNonCompliantValidation(double minimizationScore = 0.5)
    {
        _validator.ValidateAsync(Arg.Any<TestPbDRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, PrivacyValidationResult>(new PrivacyValidationResult
            {
                RequestTypeName = nameof(TestPbDRequest),
                Violations =
                [
                    new PrivacyViolation(
                        "ReferralSource",
                        PrivacyViolationType.DataMinimization,
                        "Not necessary for processing",
                        MinimizationSeverity.Warning)
                ],
                MinimizationReport = new MinimizationReport
                {
                    RequestTypeName = nameof(TestPbDRequest),
                    NecessaryFields = [new PrivacyFieldInfo("ProductId", null, true)],
                    UnnecessaryFields = [new UnnecessaryFieldInfo("ReferralSource", "Analytics", true, MinimizationSeverity.Warning)],
                    MinimizationScore = minimizationScore,
                    Recommendations = ["Remove ReferralSource"],
                    AnalyzedAtUtc = FixedNow
                },
                ValidatedAtUtc = FixedNow
            }));
    }

    private void SetupValidatorReturnsLeft()
    {
        var error = EncinaErrors.Create("pbd.validator_error", "Validator infrastructure failure");
        _validator.ValidateAsync(Arg.Any<TestPbDRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, PrivacyValidationResult>(error));
    }

    #region Enforcement Mode Tests

    [Fact]
    public async Task Handle_WhenEnforcementDisabled_SkipsValidation()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Disabled
        });

        var result = await sut.Handle(
            new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        ((string)result).ShouldBe("handler-result");
        await _validator.DidNotReceive()
            .ValidateAsync(Arg.Any<TestPbDRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenNoAttribute_SkipsValidation()
    {
        var sut = CreateSutWithoutAttribute();

        var result = await sut.Handle(
            new TestNoPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        ((string)result).ShouldBe("handler-result");
        await _validator.DidNotReceive()
            .ValidateAsync(Arg.Any<TestNoPbDRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region Block Mode Tests

    [Fact]
    public async Task Handle_BlockMode_WhenCompliant_CallsNextStep()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Block
        });
        SetupCompliantValidation();

        var result = await sut.Handle(
            new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        ((string)result).ShouldBe("handler-result");
    }

    [Fact]
    public async Task Handle_BlockMode_WhenViolations_ReturnsError()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Block
        });
        SetupNonCompliantValidation();

        var result = await sut.Handle(
            new TestPbDRequest(), _context, FailNext(), CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.DataMinimizationViolationCode);
    }

    [Fact]
    public async Task Handle_BlockMode_WhenScoreBelowThreshold_ReturnsError()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Block,
            MinimizationScoreThreshold = 0.7
        });
        // Score 0.5 is below threshold 0.7 but the request is otherwise compliant (no violations list)
        _validator.ValidateAsync(Arg.Any<TestPbDRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, PrivacyValidationResult>(new PrivacyValidationResult
            {
                RequestTypeName = nameof(TestPbDRequest),
                Violations = [],
                MinimizationReport = new MinimizationReport
                {
                    RequestTypeName = nameof(TestPbDRequest),
                    NecessaryFields = [new PrivacyFieldInfo("ProductId", null, true)],
                    UnnecessaryFields = [new UnnecessaryFieldInfo("ReferralSource", "Analytics", true, MinimizationSeverity.Warning)],
                    MinimizationScore = 0.5,
                    Recommendations = ["Remove ReferralSource"],
                    AnalyzedAtUtc = FixedNow
                },
                ValidatedAtUtc = FixedNow
            }));

        var result = await sut.Handle(
            new TestPbDRequest(), _context, FailNext(), CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.MinimizationScoreBelowThresholdCode);
    }

    #endregion

    #region Warn Mode Tests

    [Fact]
    public async Task Handle_WarnMode_WhenViolations_CallsNextStep()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Warn
        });
        SetupNonCompliantValidation();

        var result = await sut.Handle(
            new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        ((string)result).ShouldBe("handler-result");
    }

    [Fact]
    public async Task Handle_WarnMode_WhenValidatorReturnsLeft_CallsNextStep()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Warn
        });
        SetupValidatorReturnsLeft();

        var result = await sut.Handle(
            new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        ((string)result).ShouldBe("handler-result");
    }

    #endregion

    #region Module Context Tests

    [Fact]
    public async Task Handle_WithModuleContext_PassesModuleIdToValidator()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Block
        });
        SetupCompliantValidation();

        var moduleContext = Substitute.For<IModuleExecutionContext>();
        moduleContext.CurrentModule.Returns("orders-module");
        _serviceProvider.GetService(typeof(IModuleExecutionContext)).Returns(moduleContext);

        await sut.Handle(
            new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        await _validator.Received(1).ValidateAsync(
            Arg.Any<TestPbDRequest>(), "orders-module", Arg.Any<CancellationToken>());
    }

    #endregion

    #region Activity Tests

    [Fact]
    public async Task Handle_WithListener_TagsActivityWithEnforcementModeTenantAndModule()
    {
        // Arrange
        const string tenantId = "tenant-activity-test";
        var stopped = new System.Collections.Concurrent.ConcurrentBag<System.Diagnostics.Activity>();
        using var listener = new System.Diagnostics.ActivityListener
        {
            ShouldListenTo = source => source.Name == "Encina.Compliance.PrivacyByDesign",
            Sample = (ref System.Diagnostics.ActivityCreationOptions<System.Diagnostics.ActivityContext> _) =>
                System.Diagnostics.ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Add
        };
        System.Diagnostics.ActivitySource.AddActivityListener(listener);

        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Block
        });
        SetupCompliantValidation();
        _context.TenantId.Returns(tenantId);

        var moduleContext = Substitute.For<IModuleExecutionContext>();
        moduleContext.CurrentModule.Returns("activity-module");
        _serviceProvider.GetService(typeof(IModuleExecutionContext)).Returns(moduleContext);

        // Act
        await sut.Handle(new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        var activity = stopped.Single(a => Equals(a.GetTagItem("encina.tenant_id"), tenantId));
        activity.GetTagItem("pbd.enforcement_mode").ShouldBe("Block");
        activity.GetTagItem("encina.module_id").ShouldBe("activity-module");
    }

    #endregion

    #region Notification Tests

    [Fact]
    public async Task Handle_WhenViolations_PublishesNotification()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Warn
        });
        SetupNonCompliantValidation();

        var encina = Substitute.For<IEncina>();
        encina.Publish(Arg.Any<DataMinimizationViolationDetected>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        _serviceProvider.GetService(typeof(IEncina)).Returns(encina);

        await sut.Handle(
            new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        await encina.Received(1).Publish(
            Arg.Is<DataMinimizationViolationDetected>(n =>
                n.RequestTypeName.Contains(nameof(TestPbDRequest)) &&
                n.Violations.Count == 1),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenEncinaNotRegistered_SkipsNotification()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Warn
        });
        SetupNonCompliantValidation();

        // IEncina not registered — returns null
        _serviceProvider.GetService(typeof(IEncina)).Returns(null as object);

        // Should not throw — notification is silently skipped
        var result = await sut.Handle(
            new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region Exception Handling Tests

    [Fact]
    public async Task Handle_WhenValidatorThrows_BlockMode_ReturnsError()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Block
        });
        _validator.ValidateAsync(Arg.Any<TestPbDRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("Validator exploded"));

        var result = await sut.Handle(
            new TestPbDRequest(), _context, FailNext(), CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.StoreErrorCode);
    }

    [Fact]
    public async Task Handle_WhenValidatorThrows_WarnMode_CallsNextStep()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Warn
        });
        _validator.ValidateAsync(Arg.Any<TestPbDRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("Validator exploded"));

        var result = await sut.Handle(
            new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        ((string)result).ShouldBe("handler-result");
    }

    #endregion

    #region Guard Clause Tests

    [Fact]
    public async Task Handle_NullRequest_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        Func<Task> act = async () => await sut.Handle(null!, _context, SuccessNext(), CancellationToken.None);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task Handle_NullContext_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        Func<Task> act = async () => await sut.Handle(new TestPbDRequest(), null!, SuccessNext(), CancellationToken.None);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("context");
    }

    [Fact]
    public async Task Handle_NullNextStep_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        Func<Task> act = async () => await sut.Handle(new TestPbDRequest(), _context, null!, CancellationToken.None);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("nextStep");
    }

    #endregion

    #region Validator Returns Left in Block Mode

    [Fact]
    public async Task Handle_BlockMode_WhenValidatorReturnsLeft_ReturnsError()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Block
        });
        SetupValidatorReturnsLeft();
        var nextStepCalled = false;

        var result = await sut.Handle(
            new TestPbDRequest(),
            _context,
            () =>
            {
                nextStepCalled = true;
                return ValueTask.FromResult<Either<EncinaError, string>>("handler-result");
            },
            CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetEncinaCode().ShouldBe("pbd.validator_error");
        nextStepCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_BlockMode_WhenAnalyzerFails_DeniesTheRequestWithoutCallingNextStep()
    {
        // Real validator over a failing analyzer: the gate cannot prove compliance, so it denies.
        var analyzer = Substitute.For<IDataMinimizationAnalyzer>();
        analyzer.AnalyzeAsync(Arg.Any<TestPbDRequest>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Left<EncinaError, MinimizationReport>(
                EncinaErrors.Create("test.analysis_failed", "analysis failed"))));
        analyzer.InspectDefaultsAsync(Arg.Any<TestPbDRequest>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>(
                System.Array.Empty<DefaultPrivacyFieldInfo>())));
        var registry = Substitute.For<IPurposeRegistry>();
        registry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, Option<PurposeDefinition>>(
                Option<PurposeDefinition>.None)));
        var validator = new DefaultPrivacyByDesignValidator(
            analyzer,
            registry,
            _timeProvider,
            NullLogger<DefaultPrivacyByDesignValidator>.Instance);
        var sut = new DataMinimizationPipelineBehavior<TestPbDRequest, string>(
            validator,
            Options.Create(new PrivacyByDesignOptions { EnforcementMode = PrivacyByDesignEnforcementMode.Block }),
            _timeProvider,
            NullLogger<DataMinimizationPipelineBehavior<TestPbDRequest, string>>.Instance,
            _serviceProvider);
        var nextStepCalled = false;

        var result = await sut.Handle(
            new TestPbDRequest(),
            _context,
            () =>
            {
                nextStepCalled = true;
                return ValueTask.FromResult<Either<EncinaError, string>>("handler-result");
            },
            CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetEncinaCode().ShouldBe("test.analysis_failed");
        nextStepCalled.ShouldBeFalse();
    }

    [Theory]
    [InlineData(PrivacyByDesignEnforcementMode.Block, false)]
    [InlineData(PrivacyByDesignEnforcementMode.Warn, true)]
    public async Task Handle_UnregisteredPurpose_DeniesInBlockModeAndWarnsInWarnMode(
        PrivacyByDesignEnforcementMode mode, bool expectNextStepCalled)
    {
        // Real validator over an empty registry: the purpose is not registered.
        var analyzer = Substitute.For<IDataMinimizationAnalyzer>();
        analyzer.AnalyzeAsync(Arg.Any<TestPbDRequest>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, MinimizationReport>(new MinimizationReport
            {
                RequestTypeName = "TestPbDRequest",
                NecessaryFields = [],
                UnnecessaryFields = [],
                MinimizationScore = 1.0,
                Recommendations = [],
                AnalyzedAtUtc = _timeProvider.GetUtcNow(),
            })));
        analyzer.InspectDefaultsAsync(Arg.Any<TestPbDRequest>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>(
                System.Array.Empty<DefaultPrivacyFieldInfo>())));
        var registry = Substitute.For<IPurposeRegistry>();
        registry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, Option<PurposeDefinition>>(
                Option<PurposeDefinition>.None)));
        var validatorLogger = new Microsoft.Extensions.Logging.Testing.FakeLogger<DefaultPrivacyByDesignValidator>();
        var behaviorLogger = new Microsoft.Extensions.Logging.Testing.FakeLogger<DataMinimizationPipelineBehavior<TestPbDRequest, string>>();
        var validator = new DefaultPrivacyByDesignValidator(
            analyzer,
            registry,
            _timeProvider,
            validatorLogger);
        var sut = new DataMinimizationPipelineBehavior<TestPbDRequest, string>(
            validator,
            Options.Create(new PrivacyByDesignOptions { EnforcementMode = mode }),
            _timeProvider,
            behaviorLogger,
            _serviceProvider);
        var nextStepCalled = false;

        var result = await sut.Handle(
            new TestPbDRequest(),
            _context,
            () =>
            {
                nextStepCalled = true;
                return ValueTask.FromResult<Either<EncinaError, string>>("handler-result");
            },
            CancellationToken.None);

        nextStepCalled.ShouldBe(expectNextStepCalled);
        result.IsLeft.ShouldBe(!expectNextStepCalled);
        // The validator always logs the unregistered purpose by code (EventId 8916).
        validatorLogger.Collector.GetSnapshot().ShouldContain(r => r.Id.Id == 8916);

        if (expectNextStepCalled)
        {
            // Warn mode: the request goes through but the pipeline warns (EventId 8906).
            behaviorLogger.Collector.GetSnapshot().ShouldContain(r => r.Id.Id == 8906);
        }
        else
        {
            // Block mode: an Internal deployment failure, never a NotFound a client could read as "already gone".
            var error = (EncinaError)result;
            error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.PurposeNotRegisteredCode);
            error.GetCategory().ShouldBe(ErrorCategory.Internal);
            behaviorLogger.Collector.GetSnapshot().ShouldContain(r => r.Id.Id == 8905);
        }
    }

    #endregion

    #region Violation Precedence Tests

    private const string FullRequestTypeName =
        "Encina.UnitTests.Compliance.PrivacyByDesign.DataMinimizationPipelineBehaviorTests+TestPbDRequest";

    private static PrivacyViolation Violation(string field, PrivacyViolationType type) =>
        new(field, type, "violation", MinimizationSeverity.Warning);

    private void SetupValidationWith(
        PrivacyViolation[] violations,
        PurposeValidationResult? purposeValidation = null,
        double? minimizationScore = 0.5)
    {
        var report = minimizationScore is null
            ? null
            : new MinimizationReport
            {
                RequestTypeName = nameof(TestPbDRequest),
                NecessaryFields = [new PrivacyFieldInfo("ProductId", null, true)],
                UnnecessaryFields = [],
                MinimizationScore = minimizationScore.Value,
                Recommendations = [],
                AnalyzedAtUtc = FixedNow
            };

        _validator.ValidateAsync(Arg.Any<TestPbDRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, PrivacyValidationResult>(new PrivacyValidationResult
            {
                RequestTypeName = nameof(TestPbDRequest),
                Violations = violations,
                MinimizationReport = report,
                PurposeValidation = purposeValidation,
                ValidatedAtUtc = FixedNow
            }));
    }

    private async Task<EncinaError> HandleInBlockModeExpectingErrorAsync()
    {
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Block
        });

        var result = await sut.Handle(
            new TestPbDRequest(), _context, FailNext(), CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        return (EncinaError)result;
    }

    [Fact]
    public async Task Handle_BlockMode_WhenAllViolationTypesPresent_PurposeLimitationWinsWithFieldsInOrder()
    {
        SetupValidationWith(
        [
            Violation("Email", PrivacyViolationType.DataMinimization),
            Violation("Campaign", PrivacyViolationType.PurposeLimitation),
            Violation("Newsletter", PrivacyViolationType.DefaultPrivacy),
            Violation("Referral", PrivacyViolationType.PurposeLimitation)
        ],
        new PurposeValidationResult("Order Processing", ["ProductId"], ["Campaign", "Referral"], false));

        var error = await HandleInBlockModeExpectingErrorAsync();

        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.PurposeLimitationViolationCode);
        error.Message.ShouldBe(PrivacyByDesignErrors.PurposeLimitationViolation(
            FullRequestTypeName, "Order Processing", ["Campaign", "Referral"]).Message);
    }

    [Fact]
    public async Task Handle_BlockMode_WhenPurposeViolationWithoutPurposeValidation_UsesUnknownPurpose()
    {
        SetupValidationWith([Violation("Campaign", PrivacyViolationType.PurposeLimitation)]);

        var error = await HandleInBlockModeExpectingErrorAsync();

        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.PurposeLimitationViolationCode);
        error.Message.ShouldBe(PrivacyByDesignErrors.PurposeLimitationViolation(
            FullRequestTypeName, "unknown", ["Campaign"]).Message);
    }

    [Fact]
    public async Task Handle_BlockMode_WhenDataMinimizationAndDefaultPrivacyViolations_DataMinimizationWinsWithItsOwnCount()
    {
        SetupValidationWith(
        [
            Violation("Newsletter", PrivacyViolationType.DefaultPrivacy),
            Violation("Email", PrivacyViolationType.DataMinimization),
            Violation("Phone", PrivacyViolationType.DataMinimization),
            Violation("Fax", PrivacyViolationType.DefaultPrivacy)
        ],
        minimizationScore: 0.25);

        var error = await HandleInBlockModeExpectingErrorAsync();

        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.DataMinimizationViolationCode);
        error.Message.ShouldBe(PrivacyByDesignErrors.DataMinimizationViolation(
            FullRequestTypeName, 2, 0.25).Message);
    }

    [Fact]
    public async Task Handle_BlockMode_WhenDataMinimizationViolationWithoutReport_ReportsZeroScore()
    {
        SetupValidationWith(
            [Violation("Email", PrivacyViolationType.DataMinimization)],
            minimizationScore: null);

        var error = await HandleInBlockModeExpectingErrorAsync();

        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.DataMinimizationViolationCode);
        error.Message.ShouldBe(PrivacyByDesignErrors.DataMinimizationViolation(
            FullRequestTypeName, 1, 0.0).Message);
    }

    [Fact]
    public async Task Handle_BlockMode_WhenOnlyDefaultPrivacyViolations_DefaultPrivacyErrorCountsThem()
    {
        SetupValidationWith(
        [
            Violation("Newsletter", PrivacyViolationType.DefaultPrivacy),
            Violation("Fax", PrivacyViolationType.DefaultPrivacy)
        ]);

        var error = await HandleInBlockModeExpectingErrorAsync();

        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.DefaultPrivacyViolationCode);
        error.Message.ShouldBe(PrivacyByDesignErrors.DefaultPrivacyViolation(FullRequestTypeName, 2).Message);
    }

    [Fact]
    public async Task Handle_WarnMode_WhenAllViolationTypesPresent_ProceedsToNextStep()
    {
        SetupValidationWith(
        [
            Violation("Campaign", PrivacyViolationType.PurposeLimitation),
            Violation("Newsletter", PrivacyViolationType.DefaultPrivacy)
        ]);
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Warn
        });

        var result = await sut.Handle(
            new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        ((string)result).ShouldBe("handler-result");
    }

    [Fact]
    public async Task Handle_WhenDefaultPrivacyViolationsAndNotificationsAvailable_PublishesOverriddenDefaultsInOrder()
    {
        SetupValidationWith(
        [
            Violation("Newsletter", PrivacyViolationType.DefaultPrivacy),
            Violation("Email", PrivacyViolationType.DataMinimization),
            Violation("Fax", PrivacyViolationType.DefaultPrivacy)
        ]);
        var encina = Substitute.For<IEncina>();
        encina.Publish(Arg.Any<DataMinimizationViolationDetected>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        encina.Publish(Arg.Any<PrivacyDefaultOverridden>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        _serviceProvider.GetService(typeof(IEncina)).Returns(encina);
        var sut = CreateSut(new PrivacyByDesignOptions
        {
            EnforcementMode = PrivacyByDesignEnforcementMode.Warn,
            MinimizationScoreThreshold = 0.0
        });

        await sut.Handle(new TestPbDRequest(), _context, SuccessNext(), CancellationToken.None);

        await encina.Received(1).Publish(
            Arg.Is<PrivacyDefaultOverridden>(n =>
                n.OverriddenFields.Count == 2
                && n.OverriddenFields[0].FieldName == "Newsletter"
                && n.OverriddenFields[1].FieldName == "Fax"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenRequestProcessesPersonalData_PublishesViolationsPrefixedWithProcessingContext()
    {
        var encina = Substitute.For<IEncina>();
        encina.Publish(Arg.Any<DataMinimizationViolationDetected>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        _serviceProvider.GetService(typeof(IEncina)).Returns(encina);
        var logger = NullLogger<DataMinimizationPipelineBehavior<TestPersonalDataRequest, string>>.Instance;
        var sut = new DataMinimizationPipelineBehavior<TestPersonalDataRequest, string>(
            _validator,
            Options.Create(new PrivacyByDesignOptions { EnforcementMode = PrivacyByDesignEnforcementMode.Warn }),
            _timeProvider,
            logger,
            _serviceProvider);
        _validator.ValidateAsync(Arg.Any<TestPersonalDataRequest>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, PrivacyValidationResult>(new PrivacyValidationResult
            {
                RequestTypeName = nameof(TestPersonalDataRequest),
                Violations = [Violation("Email", PrivacyViolationType.DataMinimization)],
                ValidatedAtUtc = FixedNow
            }));

        await sut.Handle(new TestPersonalDataRequest(), _context, SuccessNext(), CancellationToken.None);

        await encina.Received(1).Publish(
            Arg.Is<DataMinimizationViolationDetected>(n =>
                n.Violations.Count == 1 && n.Violations[0].Message == "[ProcessesPersonalData] violation"),
            Arg.Any<CancellationToken>());
    }

    #endregion

    #region Test Helper Types

    [EnforceDataMinimization(Purpose = "Order Processing")]
    [ProcessesPersonalData]
    public sealed class TestPersonalDataRequest : IRequest<string>
    {
        public string Email { get; set; } = "";
    }

    /// <summary>Stands in for the GDPR attribute, which the behavior detects by type name only.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ProcessesPersonalDataAttribute : Attribute;

    [EnforceDataMinimization(Purpose = "Order Processing")]
    public sealed class TestPbDRequest : IRequest<string>
    {
        public string ProductId { get; set; } = "";

        [NotStrictlyNecessary(Reason = "Analytics")]
        public string? ReferralSource { get; set; }
    }

    public sealed class TestNoPbDRequest : IRequest<string>
    {
        public string Name { get; set; } = "";
    }

    #endregion
}
