#pragma warning disable CA2012 // Use ValueTasks correctly

using Encina.Compliance.PrivacyByDesign;
using Encina.Compliance.PrivacyByDesign.Model;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.PrivacyByDesign;

/// <summary>
/// Unit tests for <see cref="DefaultPrivacyByDesignValidator"/>.
/// </summary>
public class DefaultPrivacyByDesignValidatorTests
{
    private readonly IDataMinimizationAnalyzer _analyzer = Substitute.For<IDataMinimizationAnalyzer>();
    private readonly IPurposeRegistry _purposeRegistry = Substitute.For<IPurposeRegistry>();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 3, 14, 12, 0, 0, TimeSpan.Zero));
    private readonly DefaultPrivacyByDesignValidator _sut;

    public DefaultPrivacyByDesignValidatorTests()
    {
        _sut = new DefaultPrivacyByDesignValidator(
            _analyzer,
            _purposeRegistry,
            _timeProvider,
            NullLogger<DefaultPrivacyByDesignValidator>.Instance);

        // Clear static caches to avoid cross-test contamination.
        DefaultDataMinimizationAnalyzer.MetadataCache.Clear();
    }

    #region Test Types

    [EnforceDataMinimization(Purpose = "Order Processing")]
    public class OrderCommand
    {
        public string ProductId { get; set; } = "";
        public int Quantity { get; set; }

        [NotStrictlyNecessary(Reason = "Analytics only")]
        public string? ReferralSource { get; set; }

        [PurposeLimitation("Marketing")]
        public string? CampaignCode { get; set; }

        [PrivacyDefault(false)]
        public bool ShareData { get; set; }
    }

    public class SimpleCommand
    {
        public string Name { get; set; } = "";
    }

    #endregion

    #region ValidateAsync — Compliant Request

    [Fact]
    public async Task ValidateAsync_NoViolations_ShouldReturnRightWithCompliantResult()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1", Quantity = 2 };

        _analyzer.AnalyzeAsync(Arg.Any<OrderCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, MinimizationReport>(new MinimizationReport
            {
                RequestTypeName = "OrderCommand",
                NecessaryFields = [new PrivacyFieldInfo("ProductId", null, true)],
                UnnecessaryFields = [],
                MinimizationScore = 1.0,
                Recommendations = [],
                AnalyzedAtUtc = _timeProvider.GetUtcNow(),
            })));

        _analyzer.InspectDefaultsAsync(Arg.Any<OrderCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>(
                System.Array.Empty<DefaultPrivacyFieldInfo>())));

        _purposeRegistry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, Option<PurposeDefinition>>(
                Some(new PurposeDefinition
                {
                    PurposeId = "test-id",
                    Name = "Order Processing",
                    Description = "Test",
                    LegalBasis = "Contract",
                    AllowedFields = ["ProductId", "Quantity", "ReferralSource", "CampaignCode", "ShareData"],
                    CreatedAtUtc = _timeProvider.GetUtcNow(),
                }))));

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsRight.ShouldBeTrue();
        var validation = (PrivacyValidationResult)result;
        validation.IsCompliant.ShouldBeTrue();
        validation.Violations.ShouldBeEmpty();
    }

    #endregion

    #region ValidateAsync — Data Minimization Violations

    [Fact]
    public async Task ValidateAsync_UnnecessaryFieldsWithValues_ShouldReturnNonCompliantResult()
    {
        // Arrange
        var request = new OrderCommand
        {
            ProductId = "P1",
            Quantity = 2,
            ReferralSource = "google",
        };

        _analyzer.AnalyzeAsync(Arg.Any<OrderCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, MinimizationReport>(new MinimizationReport
            {
                RequestTypeName = "OrderCommand",
                NecessaryFields = [new PrivacyFieldInfo("ProductId", null, true)],
                UnnecessaryFields =
                [
                    new UnnecessaryFieldInfo("ReferralSource", "Analytics only", true, MinimizationSeverity.Warning),
                ],
                MinimizationScore = 0.5,
                Recommendations = ["Consider removing 'ReferralSource'"],
                AnalyzedAtUtc = _timeProvider.GetUtcNow(),
            })));

        _analyzer.InspectDefaultsAsync(Arg.Any<OrderCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>(
                System.Array.Empty<DefaultPrivacyFieldInfo>())));

        _purposeRegistry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, Option<PurposeDefinition>>(
                Some(new PurposeDefinition
                {
                    PurposeId = "test-id",
                    Name = "Order Processing",
                    Description = "Test",
                    LegalBasis = "Contract",
                    AllowedFields = ["ProductId", "Quantity", "ReferralSource", "CampaignCode", "ShareData"],
                    CreatedAtUtc = _timeProvider.GetUtcNow(),
                }))));

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsRight.ShouldBeTrue();
        var validation = (PrivacyValidationResult)result;
        validation.IsCompliant.ShouldBeFalse();
        validation.Violations.ShouldContain(v =>
            v.ViolationType == PrivacyViolationType.DataMinimization
            && v.FieldName == "ReferralSource");
    }

    #endregion

    #region ValidateAsync — ModuleId Propagation

    [Fact]
    public async Task ValidateAsync_WithModuleId_ShouldPassModuleIdToRegistryAndSetOnResult()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1", Quantity = 1 };
        SetupAnalyzerReturnsCompliantReport();
        SetupAnalyzerReturnsEmptyDefaults();

        _purposeRegistry.GetPurposeAsync("Order Processing", "sales-module", Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, Option<PurposeDefinition>>(
                Some(new PurposeDefinition
                {
                    PurposeId = "test-id",
                    Name = "Order Processing",
                    Description = "Test",
                    LegalBasis = "Contract",
                    AllowedFields = ["ProductId", "Quantity"],
                    CreatedAtUtc = _timeProvider.GetUtcNow(),
                }))));

        // Act
        var result = await _sut.ValidateAsync(request, moduleId: "sales-module");

        // Assert
        result.IsRight.ShouldBeTrue();
        var validation = (PrivacyValidationResult)result;
        validation.ModuleId.ShouldBe("sales-module");
        await _purposeRegistry.Received(1).GetPurposeAsync("Order Processing", "sales-module", Arg.Any<CancellationToken>());
    }

    #endregion

    #region ValidateAsync — Exception Handling

    [Fact]
    public async Task ValidateAsync_AnalyzerThrowsException_ShouldReturnLeftWithStoreError()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1" };

        _analyzer.AnalyzeAsync(Arg.Any<OrderCommand>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("Analyzer failed"));

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.StoreErrorCode);
        error.Message.ShouldContain("Analyzer failed");
    }

    #endregion

    #region ValidateAsync — ValidatedAtUtc

    [Fact]
    public async Task ValidateAsync_ShouldSetValidatedAtUtcFromTimeProvider()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1" };
        SetupAnalyzerReturnsCompliantReport();
        SetupAnalyzerReturnsEmptyDefaults();
        SetupRegistryReturnsAllFieldsAllowed();

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsRight.ShouldBeTrue();
        var validation = (PrivacyValidationResult)result;
        validation.ValidatedAtUtc.ShouldBe(_timeProvider.GetUtcNow());
    }

    #endregion

    #region ValidateAsync — ModuleId on Result

    [Fact]
    public async Task ValidateAsync_WithoutModuleId_ShouldSetModuleIdToNull()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1" };
        SetupAnalyzerReturnsCompliantReport();
        SetupAnalyzerReturnsEmptyDefaults();
        SetupRegistryReturnsAllFieldsAllowed();

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsRight.ShouldBeTrue();
        var validation = (PrivacyValidationResult)result;
        validation.ModuleId.ShouldBeNull();
    }

    #endregion

    #region AnalyzeMinimizationAsync

    [Fact]
    public async Task AnalyzeMinimizationAsync_ShouldDelegateToAnalyzer()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1" };
        SetupAnalyzerReturnsCompliantReport();

        // Act
        var result = await _sut.AnalyzeMinimizationAsync(request);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _analyzer.Received(1).AnalyzeAsync(request, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnalyzeMinimizationAsync_NullRequest_ShouldThrowArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _sut.AnalyzeMinimizationAsync<OrderCommand>(null!);

        // Assert
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("request");
    }

    #endregion

    #region ValidatePurposeLimitationAsync — With Registered Purpose

    [Fact]
    public async Task ValidatePurposeLimitationAsync_WithRegisteredPurpose_ShouldValidateAgainstAllowedFields()
    {
        // Arrange
        var request = new OrderCommand
        {
            ProductId = "P1",
            Quantity = 2,
            CampaignCode = "CAMP-1",
        };

        _purposeRegistry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, Option<PurposeDefinition>>(
                Some(new PurposeDefinition
                {
                    PurposeId = "test-id",
                    Name = "Order Processing",
                    Description = "Test",
                    LegalBasis = "Contract",
                    AllowedFields = ["ProductId", "Quantity"],
                    CreatedAtUtc = _timeProvider.GetUtcNow(),
                }))));

        // Act
        var result = await _sut.ValidatePurposeLimitationAsync(request, "Order Processing");

        // Assert
        result.IsRight.ShouldBeTrue();
        var purposeResult = (PurposeValidationResult)result;
        purposeResult.ViolatingFields.ShouldContain("CampaignCode");
        purposeResult.AllowedFields.ShouldContain("ProductId");
        purposeResult.AllowedFields.ShouldContain("Quantity");
        purposeResult.IsValid.ShouldBeFalse();
    }

    #endregion

    #region ValidatePurposeLimitationAsync — Without Registered Purpose

    [Fact]
    public async Task ValidatePurposeLimitationAsync_WithoutRegisteredPurpose_ReturnsPurposeNotRegisteredWhateverTheAttributesSay()
    {
        // Arrange: no field violates its attribute, so the old attribute fallback would have returned Right(valid).
        var request = new OrderCommand { ProductId = "P1" };
        SetupRegistryReturnsNone();

        // Act
        var result = await _sut.ValidatePurposeLimitationAsync(request, "Order Processing");

        // Assert: a deployment failure (Internal), never a NotFound that a client could read as "already gone".
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetEncinaCode().ShouldBe(PrivacyByDesignErrors.PurposeNotRegisteredCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task ValidatePurposeLimitationAsync_WithoutRegisteredPurpose_LogsTheCodeNotThePurpose()
    {
        // Arrange
        var logger = new FakeLogger<DefaultPrivacyByDesignValidator>();
        var sut = CreateSut(logger, new PrivacyByDesignOptions());
        SetupRegistryReturnsNone();

        // Act
        await sut.ValidatePurposeLimitationAsync(new OrderCommand { ProductId = "P1" }, "Order Processing");

        // Assert
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain(PrivacyByDesignErrors.PurposeNotRegisteredCode);
        record.Message.ShouldNotContain("Order Processing");
    }

    [Fact]
    public async Task ValidateAsync_UnregisteredDeclaredPurpose_ReturnsLeftAndNeverARightResult()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1", Quantity = 1 };
        SetupAnalyzerReturnsCompliantReport();
        SetupAnalyzerReturnsEmptyDefaults();
        SetupRegistryReturnsNone();

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetEncinaCode().ShouldBe(PrivacyByDesignErrors.PurposeNotRegisteredCode);
    }

    [Fact]
    public async Task ValidateAsync_UnregisteredDeclaredPurpose_StillInspectsDefaultsAndLogsTheCollectedViolations()
    {
        // Arrange: a minimization violation was collected before the purpose check failed.
        var logger = new FakeLogger<DefaultPrivacyByDesignValidator>();
        var sut = CreateSut(logger, new PrivacyByDesignOptions());
        _analyzer.AnalyzeAsync(Arg.Any<OrderCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, MinimizationReport>(new MinimizationReport
            {
                RequestTypeName = "OrderCommand",
                NecessaryFields = [],
                UnnecessaryFields = [new UnnecessaryFieldInfo("ReferralSource", "Analytics only", true, MinimizationSeverity.Warning)],
                MinimizationScore = 0.5,
                Recommendations = [],
                AnalyzedAtUtc = _timeProvider.GetUtcNow(),
            })));
        SetupAnalyzerReturnsEmptyDefaults();
        SetupRegistryReturnsNone();

        // Act
        var result = await sut.ValidateAsync(new OrderCommand { ProductId = "P1", ReferralSource = "google" });

        // Assert: the validation still fails, but the defaults check ran and the collected violation is logged at Warning (8918),
        // so an operator running at Information still learns about it.
        result.IsLeft.ShouldBeTrue();
        await _analyzer.Received(1).InspectDefaultsAsync(Arg.Any<OrderCommand>(), Arg.Any<CancellationToken>());
        var collected = logger.Collector.GetSnapshot().Single(r => r.Id.Id == 8918);
        collected.Level.ShouldBe(LogLevel.Warning);
        collected.Message.ShouldContain("ViolationCount=1");
    }

    [Fact]
    public async Task AddEncinaPrivacyByDesign_PurposesAddedThroughConfigure_AreRegisteredAtStartup()
    {
        // Arrange: purposes added by a later Configure call are invisible to the registration-time options
        // instance, so the hosted service must always be registered.
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaPrivacyByDesign();
        services.Configure<PrivacyByDesignOptions>(o => o.AddPurpose("Later Purpose", p =>
        {
            p.Description = "Added after registration";
            p.LegalBasis = "Contract";
            p.AllowedFields.Add("ProductId");
        }));
        using var provider = services.BuildServiceProvider();

        // Act
        foreach (var hosted in provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>())
        {
            await hosted.StartAsync(CancellationToken.None);
        }

        // Assert
        var registry = provider.GetRequiredService<IPurposeRegistry>();
        var found = await registry.GetPurposeAsync("Later Purpose");
        found.IsRight.ShouldBeTrue();
        found.Match(o => o.IsSome, _ => false).ShouldBeTrue();
    }

    [Fact]
    public async Task ValidatePurposeLimitationAsync_WithoutRegisteredPurposeAndExplicitOptOut_FallsBackToAttributesAndLogsIt()
    {
        // Arrange
        var logger = new FakeLogger<DefaultPrivacyByDesignValidator>();
        var sut = CreateSut(logger, new PrivacyByDesignOptions { AllowUnregisteredPurposeAttributeFallback = true });
        var request = new OrderCommand { ProductId = "P1", CampaignCode = "CAMP-1" };
        SetupRegistryReturnsNone();

        // Act
        var result = await sut.ValidatePurposeLimitationAsync(request, "Order Processing");

        // Assert: CampaignCode has [PurposeLimitation("Marketing")], which differs from the declared purpose.
        result.IsRight.ShouldBeTrue();
        var purposeResult = (PurposeValidationResult)result;
        purposeResult.ViolatingFields.ShouldContain("CampaignCode");
        purposeResult.IsValid.ShouldBeFalse();

        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain(PrivacyByDesignErrors.PurposeNotRegisteredCode);
        record.Message.ShouldNotContain("Order Processing");
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task AddEncinaPrivacyByDesign_OptOutOption_ReachesTheResolvedValidator(bool optOut, bool expectRight)
    {
        // Arrange: the real registration, validated, with an empty registry.
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddLogging();
        services.AddEncinaPrivacyByDesign(o => o.AllowUnregisteredPurposeAttributeFallback = optOut);
        using var provider = services.BuildServiceProvider(
            new Microsoft.Extensions.DependencyInjection.ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true,
            });
        using var scope = provider.CreateScope();
        var validator = scope.ServiceProvider.GetRequiredService<IPrivacyByDesignValidator>();

        // Act
        var result = await validator.ValidatePurposeLimitationAsync(new OrderCommand { ProductId = "P1" }, "Order Processing");

        // Assert
        result.IsRight.ShouldBe(expectRight);
    }

    [Fact]
    public async Task ValidatePurposeLimitationAsync_RegistryLookupFailsWithExplicitOptOut_StillReturnsLeft()
    {
        // Arrange
        var sut = CreateSut(
            NullLogger<DefaultPrivacyByDesignValidator>.Instance,
            new PrivacyByDesignOptions { AllowUnregisteredPurposeAttributeFallback = true });
        _purposeRegistry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Left<EncinaError, Option<PurposeDefinition>>(
                EncinaErrors.Create("test.lookup_failed", "lookup failed"))));

        // Act
        var result = await sut.ValidatePurposeLimitationAsync(new OrderCommand { ProductId = "P1" }, "Order Processing");

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetEncinaCode().ShouldBe("test.lookup_failed");
    }

    [Fact]
    public async Task ValidatePurposeLimitationAsync_RegisteredPurposeWithExplicitOptOut_UsesTheRegistryAndLogsNothing()
    {
        // Arrange
        var logger = new FakeLogger<DefaultPrivacyByDesignValidator>();
        var sut = CreateSut(logger, new PrivacyByDesignOptions { AllowUnregisteredPurposeAttributeFallback = true });
        SetupRegistryReturnsAllFieldsAllowed();

        // Act
        var result = await sut.ValidatePurposeLimitationAsync(
            new OrderCommand { ProductId = "P1", CampaignCode = "CAMP-1" }, "Order Processing");

        // Assert
        result.IsRight.ShouldBeTrue();
        ((PurposeValidationResult)result).IsValid.ShouldBeTrue();
        logger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    #endregion

    #region ValidatePurposeLimitationAsync — Null Guards

    [Fact]
    public async Task ValidatePurposeLimitationAsync_NullRequest_ShouldThrowArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _sut.ValidatePurposeLimitationAsync<OrderCommand>(null!, "Order Processing");

        // Assert
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task ValidatePurposeLimitationAsync_NullPurpose_ShouldThrowArgumentNullException()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1" };

        // Act
        Func<Task> act = async () => await _sut.ValidatePurposeLimitationAsync(request, null!);

        // Assert
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("purpose");
    }

    #endregion

    #region ValidateDefaultsAsync

    [Fact]
    public async Task ValidateDefaultsAsync_ShouldDelegateToAnalyzerInspectDefaultsAsync()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1" };
        SetupAnalyzerReturnsEmptyDefaults();

        // Act
        var result = await _sut.ValidateDefaultsAsync(request);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _analyzer.Received(1).InspectDefaultsAsync(request, Arg.Any<CancellationToken>());
    }

    #endregion

    #region ValidateAsync — Default Privacy Violations

    [Fact]
    public async Task ValidateAsync_DefaultDeviates_ShouldAddDefaultPrivacyViolationOnlyForMismatches()
    {
        // Arrange
        var request = new SimpleCommand { Name = "n" };
        _analyzer.AnalyzeAsync(Arg.Any<SimpleCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, MinimizationReport>(new MinimizationReport
            {
                RequestTypeName = "SimpleCommand",
                NecessaryFields = [],
                UnnecessaryFields = [],
                MinimizationScore = 1.0,
                Recommendations = [],
                AnalyzedAtUtc = _timeProvider.GetUtcNow(),
            })));
        _analyzer.InspectDefaultsAsync(Arg.Any<SimpleCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>(
                new[]
                {
                    new DefaultPrivacyFieldInfo("ShareData", false, true, false),
                    new DefaultPrivacyFieldInfo("Consent", null, null, false),
                    new DefaultPrivacyFieldInfo("Matching", false, false, true),
                })));

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsRight.ShouldBeTrue();
        var validation = (PrivacyValidationResult)result;
        validation.Violations.Count.ShouldBe(2);
        validation.Violations.ShouldAllBe(v => v.ViolationType == PrivacyViolationType.DefaultPrivacy);
        validation.Violations.Select(v => v.FieldName).ShouldBe(["ShareData", "Consent"]);
        validation.Violations[0].Message.ShouldContain("expected: False, actual: True");
        validation.Violations[1].Message.ShouldContain("expected: null, actual: null");
    }

    [Fact]
    public async Task ValidateAsync_DefaultsInspectionFails_ShouldReturnLeftWithThatError()
    {
        // Arrange
        var request = new SimpleCommand { Name = "n" };
        _analyzer.AnalyzeAsync(Arg.Any<SimpleCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, MinimizationReport>(new MinimizationReport
            {
                RequestTypeName = "SimpleCommand",
                NecessaryFields = [],
                UnnecessaryFields = [],
                MinimizationScore = 1.0,
                Recommendations = [],
                AnalyzedAtUtc = _timeProvider.GetUtcNow(),
            })));
        _analyzer.InspectDefaultsAsync(Arg.Any<SimpleCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Left<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>(
                EncinaErrors.Create("test.defaults_failed", "inspection failed"))));

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetEncinaCode().ShouldBe("test.defaults_failed");
    }

    #endregion

    #region Fail Closed — A check that cannot run is never compliant

    [Fact]
    public async Task ValidateAsync_MinimizationAnalysisFails_ShouldReturnLeftWithThatError()
    {
        // Arrange
        var request = new SimpleCommand { Name = "n" };
        _analyzer.AnalyzeAsync(Arg.Any<SimpleCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Left<EncinaError, MinimizationReport>(
                EncinaErrors.Create("test.analysis_failed", "analysis failed"))));
        _analyzer.InspectDefaultsAsync(Arg.Any<SimpleCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>(
                System.Array.Empty<DefaultPrivacyFieldInfo>())));

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetEncinaCode().ShouldBe("test.analysis_failed");
    }

    [Fact]
    public async Task ValidateAsync_PurposeRegistryReturnsLeft_ShouldReturnLeftWithThatError()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1" };
        SetupAnalyzerReturnsCompliantReport();
        SetupAnalyzerReturnsEmptyDefaults();
        SetupRegistryReturnsLeft();

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetEncinaCode().ShouldBe("test.registry_failed");
    }

    [Fact]
    public async Task ValidateAsync_PurposeValidationFails_ShouldReturnLeftWithStoreError()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1" };
        SetupAnalyzerReturnsCompliantReport();
        SetupAnalyzerReturnsEmptyDefaults();
        _purposeRegistry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("Registry exploded"));

        // Act
        var result = await _sut.ValidateAsync(request);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetEncinaCode().ShouldBe(PrivacyByDesignErrors.StoreErrorCode);
    }

    [Fact]
    public async Task ValidatePurposeLimitationAsync_PurposeRegistryReturnsLeft_ShouldReturnLeftWithThatError()
    {
        // Arrange
        var request = new OrderCommand { ProductId = "P1" };
        SetupRegistryReturnsLeft();

        // Act
        var result = await _sut.ValidatePurposeLimitationAsync(request, "Order Processing");

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetEncinaCode().ShouldBe("test.registry_failed");
    }

    #endregion

    #region Helpers

    private void SetupAnalyzerReturnsCompliantReport()
    {
        _analyzer.AnalyzeAsync(Arg.Any<OrderCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, MinimizationReport>(new MinimizationReport
            {
                RequestTypeName = "OrderCommand",
                NecessaryFields = [new PrivacyFieldInfo("ProductId", null, true)],
                UnnecessaryFields = [],
                MinimizationScore = 1.0,
                Recommendations = [],
                AnalyzedAtUtc = _timeProvider.GetUtcNow(),
            })));
    }

    private DefaultPrivacyByDesignValidator CreateSut(
        Microsoft.Extensions.Logging.ILogger<DefaultPrivacyByDesignValidator> logger,
        PrivacyByDesignOptions options) =>
        new(_analyzer, _purposeRegistry, _timeProvider, logger, Options.Create(options));

    private void SetupRegistryReturnsNone() =>
        _purposeRegistry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, Option<PurposeDefinition>>(
                Option<PurposeDefinition>.None)));

    private void SetupRegistryReturnsAllFieldsAllowed() =>
        _purposeRegistry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, Option<PurposeDefinition>>(
                Some(new PurposeDefinition
                {
                    PurposeId = "test-id",
                    Name = "Order Processing",
                    Description = "Test",
                    LegalBasis = "Contract",
                    AllowedFields = ["ProductId", "Quantity", "ReferralSource", "CampaignCode", "ShareData"],
                    CreatedAtUtc = _timeProvider.GetUtcNow(),
                }))));

    private void SetupRegistryReturnsLeft() =>
        _purposeRegistry.GetPurposeAsync("Order Processing", Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Left<EncinaError, Option<PurposeDefinition>>(
                EncinaErrors.Create("test.registry_failed", "registry failed"))));

    private void SetupAnalyzerReturnsEmptyDefaults()
    {
        _analyzer.InspectDefaultsAsync(Arg.Any<OrderCommand>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>(
                System.Array.Empty<DefaultPrivacyFieldInfo>())));
    }

    #endregion
}
