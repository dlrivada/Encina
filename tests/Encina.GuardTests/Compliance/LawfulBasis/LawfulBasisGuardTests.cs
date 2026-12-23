using System.Reflection;
using Encina.Compliance.GDPR;
using Encina.Compliance.LawfulBasis;
using Encina.Compliance.LawfulBasis.Abstractions;
using Encina.Compliance.LawfulBasis.AutoRegistration;
using Encina.Compliance.LawfulBasis.Health;
using Encina.Compliance.LawfulBasis.ReadModels;
using Encina.Compliance.LawfulBasis.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using GDPRLawfulBasis = Encina.Compliance.GDPR.LawfulBasis;

namespace Encina.GuardTests.Compliance.LawfulBasis;

/// <summary>
/// Guard tests for lawful basis module classes to verify null parameter handling in constructors.
/// </summary>
public class LawfulBasisGuardTests
{
    #region LawfulBasisErrors Guards

    [Fact]
    public void LawfulBasisErrors_InvalidParameter_ReturnsErrorWithItsCode()
    {
        var error = global::Encina.Compliance.LawfulBasis.Errors.LawfulBasisErrors.InvalidParameter("reason", "Revoke");

        error.GetCode().IfNone(string.Empty).ShouldBe("lawfulbasis.invalid_parameter");
    }

    #endregion

    #region LawfulBasisValidationPipelineBehavior Guards

    [global::Encina.Compliance.GDPR.LawfulBasis(GDPRLawfulBasis.Consent, Purpose = "Marketing")]
    public sealed record GuardConsentRequest : IRequest<string>;

    [Fact]
    public async Task Handle_ConsentRequestWithoutSubjectId_ReturnsSubjectIdMissing()
    {
        var behavior = new LawfulBasisValidationPipelineBehavior<GuardConsentRequest, string>(
            Substitute.For<ILawfulBasisService>(),
            Substitute.For<ILawfulBasisSubjectIdExtractor>(),
            Microsoft.Extensions.Options.Options.Create(new LawfulBasisOptions()),
            NullLogger<LawfulBasisValidationPipelineBehavior<GuardConsentRequest, string>>.Instance,
            Substitute.For<IConsentStatusProvider>());
        RequestHandlerCallback<string> next = () =>
            new ValueTask<LanguageExt.Either<EncinaError, string>>(
                LanguageExt.Prelude.Right<EncinaError, string>("ok"));

        var result = await behavior.Handle(
            new GuardConsentRequest(), Substitute.For<IRequestContext>(), next, CancellationToken.None);

        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(GDPRErrors.SubjectIdMissingCode);
    }

    #endregion

    #region DefaultLawfulBasisService Guards

    private static readonly string?[] BlankValues = [null, string.Empty, "   "];

    private static readonly string[] CreateLiaStringParameters =
    [
        "reference", "name", "purpose", "legitimateInterest", "benefits", "consequencesIfNotProcessed",
        "necessityJustification", "dataMinimisationNotes", "natureOfData", "reasonableExpectations",
        "impactAssessment", "assessedBy"
    ];

    public static TheoryData<string?> Blanks => new(BlankValues);

    public static TheoryData<string, string?> CreateLiaBlankStrings
    {
        get
        {
            var data = new TheoryData<string, string?>();
            foreach (var parameter in CreateLiaStringParameters)
            {
                foreach (var blank in BlankValues)
                {
                    data.Add(parameter, blank);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Blanks))]
    public async Task RegisterAsync_BlankRequestTypeName_ReturnsInvalidParameter(string? blank)
    {
        var result = await CreateService().RegisterAsync(
            Guid.NewGuid(), blank!, GDPRLawfulBasis.Contract, null, null, null, null);

        ShouldBeInvalidParameter(result.Match(_ => default(EncinaError?), e => e), "requestTypeName");
    }

    [Theory]
    [MemberData(nameof(CreateLiaBlankStrings))]
    public async Task CreateLIAAsync_BlankRequiredString_ReturnsInvalidParameter(string parameter, string? blank)
    {
        var result = await CreateLiaWithAsync(parameter, blank);

        ShouldBeInvalidParameter(result.Match(_ => default(EncinaError?), e => e), parameter);
    }

    [Theory]
    [InlineData("alternativesConsidered")]
    [InlineData("safeguards")]
    public async Task CreateLIAAsync_NullList_ReturnsInvalidParameter(string parameter)
    {
        var result = await CreateLiaWithAsync(parameter, null);

        ShouldBeInvalidParameter(result.Match(_ => default(EncinaError?), e => e), parameter);
    }

    [Theory]
    [MemberData(nameof(Blanks))]
    public async Task RevokeAsync_BlankReason_ReturnsInvalidParameter(string? blank)
    {
        var id = ArrangeActiveRegistration();

        var result = await CreateService().RevokeAsync(id, blank!);

        ShouldBeInvalidParameter(result.Match(_ => default(EncinaError?), e => e), "reason");
    }

    [Theory]
    [MemberData(nameof(Blanks))]
    public async Task ApproveLIAAsync_BlankConclusion_ReturnsInvalidParameter(string? blank)
    {
        var id = ArrangeLia(approved: false);

        var result = await CreateService().ApproveLIAAsync(id, blank!, "DPO");

        ShouldBeInvalidParameter(result.Match(_ => default(EncinaError?), e => e), "conclusion");
    }

    [Theory]
    [MemberData(nameof(Blanks))]
    public async Task ApproveLIAAsync_BlankApprovedBy_ReturnsInvalidParameter(string? blank)
    {
        var id = ArrangeLia(approved: false);

        var result = await CreateService().ApproveLIAAsync(id, "conclusion", blank!);

        ShouldBeInvalidParameter(result.Match(_ => default(EncinaError?), e => e), "approvedBy");
    }

    [Theory]
    [MemberData(nameof(Blanks))]
    public async Task RejectLIAAsync_BlankConclusion_ReturnsInvalidParameter(string? blank)
    {
        var id = ArrangeLia(approved: false);

        var result = await CreateService().RejectLIAAsync(id, blank!, "DPO");

        ShouldBeInvalidParameter(result.Match(_ => default(EncinaError?), e => e), "conclusion");
    }

    [Theory]
    [MemberData(nameof(Blanks))]
    public async Task RejectLIAAsync_BlankRejectedBy_ReturnsInvalidParameter(string? blank)
    {
        var id = ArrangeLia(approved: false);

        var result = await CreateService().RejectLIAAsync(id, "conclusion", blank!);

        ShouldBeInvalidParameter(result.Match(_ => default(EncinaError?), e => e), "rejectedBy");
    }

    [Theory]
    [MemberData(nameof(Blanks))]
    public async Task ScheduleLIAReviewAsync_BlankScheduledBy_ReturnsInvalidParameter(string? blank)
    {
        var id = ArrangeLia(approved: true);

        var result = await CreateService().ScheduleLIAReviewAsync(id, _timeProvider.GetUtcNow().AddDays(1), blank!);

        ShouldBeInvalidParameter(result.Match(_ => default(EncinaError?), e => e), "scheduledBy");
    }

    private DefaultLawfulBasisService CreateService() => new(
        _registrationRepository, _liaRepository, _registrationReadModels, _liaReadModels,
        _cache, _timeProvider, _serviceLogger);

    private static void ShouldBeInvalidParameter(EncinaError? error, string parameterName)
    {
        var actual = error.ShouldNotBeNull();
        actual.GetCode().IfNone(string.Empty).ShouldBe(
            global::Encina.Compliance.LawfulBasis.Errors.LawfulBasisErrors.InvalidParameterCode);
        actual.GetCategory().ShouldBe(ErrorCategory.Validation);
        actual.GetDetails()["parameterName"].ShouldBe(parameterName);
    }

    private ValueTask<LanguageExt.Either<EncinaError, Guid>> CreateLiaWithAsync(string parameter, string? value)
    {
        string Text(string name) => name == parameter ? value! : name;
        IReadOnlyList<string> List(string name) => name == parameter ? null! : [name];

        return CreateService().CreateLIAAsync(
            Guid.NewGuid(), Text("reference"), Text("name"), Text("purpose"), Text("legitimateInterest"),
            Text("benefits"), Text("consequencesIfNotProcessed"), Text("necessityJustification"),
            List("alternativesConsidered"), Text("dataMinimisationNotes"), Text("natureOfData"),
            Text("reasonableExpectations"), Text("impactAssessment"), List("safeguards"),
            Text("assessedBy"), dpoInvolvement: true);
    }

    private Guid ArrangeActiveRegistration()
    {
        var id = Guid.NewGuid();
        var aggregate = global::Encina.Compliance.LawfulBasis.Aggregates.LawfulBasisAggregate.Register(
            id, "RequestType", GDPRLawfulBasis.Contract, null, null, null, null, _timeProvider.GetUtcNow());
        _registrationRepository.LoadAsync(id, Arg.Any<CancellationToken>()).Returns(
            LanguageExt.Prelude.Right<EncinaError, global::Encina.Compliance.LawfulBasis.Aggregates.LawfulBasisAggregate>(aggregate));
        return id;
    }

    private Guid ArrangeLia(bool approved)
    {
        var id = Guid.NewGuid();
        var aggregate = global::Encina.Compliance.LawfulBasis.Aggregates.LIAAggregate.Create(
            id, "LIA-1", "name", "purpose", "interest", "benefits", "consequences", "necessity",
            ["alternative"], "minimisation", "data", "expectations", "impact", ["safeguard"], "DPO",
            dpoInvolvement: true, _timeProvider.GetUtcNow());
        if (approved)
        {
            aggregate.Approve("conclusion", "DPO", _timeProvider.GetUtcNow());
        }

        _liaRepository.LoadAsync(id, Arg.Any<CancellationToken>()).Returns(
            LanguageExt.Prelude.Right<EncinaError, global::Encina.Compliance.LawfulBasis.Aggregates.LIAAggregate>(aggregate));
        return id;
    }

    private readonly IAggregateRepository<global::Encina.Compliance.LawfulBasis.Aggregates.LawfulBasisAggregate> _registrationRepository =
        Substitute.For<IAggregateRepository<global::Encina.Compliance.LawfulBasis.Aggregates.LawfulBasisAggregate>>();

    private readonly IAggregateRepository<global::Encina.Compliance.LawfulBasis.Aggregates.LIAAggregate> _liaRepository =
        Substitute.For<IAggregateRepository<global::Encina.Compliance.LawfulBasis.Aggregates.LIAAggregate>>();

    private readonly IReadModelRepository<LawfulBasisReadModel> _registrationReadModels =
        Substitute.For<IReadModelRepository<LawfulBasisReadModel>>();

    private readonly IReadModelRepository<LIAReadModel> _liaReadModels =
        Substitute.For<IReadModelRepository<LIAReadModel>>();

    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly TimeProvider _timeProvider = TimeProvider.System;
    private readonly ILogger<DefaultLawfulBasisService> _serviceLogger = NullLogger<DefaultLawfulBasisService>.Instance;

    [Fact]
    public void DefaultLawfulBasisService_NullRegistrationRepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLawfulBasisService(
            null!, _liaRepository, _registrationReadModels, _liaReadModels,
            _cache, _timeProvider, _serviceLogger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("registrationRepository");
    }

    [Fact]
    public void DefaultLawfulBasisService_NullLIARepository_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLawfulBasisService(
            _registrationRepository, null!, _registrationReadModels, _liaReadModels,
            _cache, _timeProvider, _serviceLogger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("liaRepository");
    }

    [Fact]
    public void DefaultLawfulBasisService_NullRegistrationReadModels_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLawfulBasisService(
            _registrationRepository, _liaRepository, null!, _liaReadModels,
            _cache, _timeProvider, _serviceLogger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("registrationReadModels");
    }

    [Fact]
    public void DefaultLawfulBasisService_NullLIAReadModels_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLawfulBasisService(
            _registrationRepository, _liaRepository, _registrationReadModels, null!,
            _cache, _timeProvider, _serviceLogger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("liaReadModels");
    }

    [Fact]
    public void DefaultLawfulBasisService_NullCache_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLawfulBasisService(
            _registrationRepository, _liaRepository, _registrationReadModels, _liaReadModels,
            null!, _timeProvider, _serviceLogger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("cache");
    }

    [Fact]
    public void DefaultLawfulBasisService_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLawfulBasisService(
            _registrationRepository, _liaRepository, _registrationReadModels, _liaReadModels,
            _cache, null!, _serviceLogger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("timeProvider");
    }

    [Fact]
    public void DefaultLawfulBasisService_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLawfulBasisService(
            _registrationRepository, _liaRepository, _registrationReadModels, _liaReadModels,
            _cache, _timeProvider, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    #region LawfulBasisHealthCheck Guards

    [Fact]
    public void LawfulBasisHealthCheck_NullServiceProvider_ThrowsArgumentNullException()
    {
        var logger = NullLogger<LawfulBasisHealthCheck>.Instance;

        var act = () => new LawfulBasisHealthCheck(null!, logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public void LawfulBasisHealthCheck_NullLogger_ThrowsArgumentNullException()
    {
        var serviceProvider = Substitute.For<IServiceProvider>();

        var act = () => new LawfulBasisHealthCheck(serviceProvider, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    #region LawfulBasisValidationPipelineBehavior Guards

    [Fact]
    public void LawfulBasisValidationPipelineBehavior_NullService_ThrowsArgumentNullException()
    {
        var extractor = Substitute.For<ILawfulBasisSubjectIdExtractor>();
        var options = Options.Create(new LawfulBasisOptions());
        var logger = NullLogger<LawfulBasisValidationPipelineBehavior<TestRequest, TestResponse>>.Instance;

        var act = () => new LawfulBasisValidationPipelineBehavior<TestRequest, TestResponse>(
            null!, extractor, options, logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("service");
    }

    [Fact]
    public void LawfulBasisValidationPipelineBehavior_NullSubjectIdExtractor_ThrowsArgumentNullException()
    {
        var service = Substitute.For<ILawfulBasisService>();
        var options = Options.Create(new LawfulBasisOptions());
        var logger = NullLogger<LawfulBasisValidationPipelineBehavior<TestRequest, TestResponse>>.Instance;

        var act = () => new LawfulBasisValidationPipelineBehavior<TestRequest, TestResponse>(
            service, null!, options, logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("subjectIdExtractor");
    }

    [Fact]
    public void LawfulBasisValidationPipelineBehavior_NullOptions_ThrowsArgumentNullException()
    {
        var service = Substitute.For<ILawfulBasisService>();
        var extractor = Substitute.For<ILawfulBasisSubjectIdExtractor>();
        var logger = NullLogger<LawfulBasisValidationPipelineBehavior<TestRequest, TestResponse>>.Instance;

        var act = () => new LawfulBasisValidationPipelineBehavior<TestRequest, TestResponse>(
            service, extractor, null!, logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void LawfulBasisValidationPipelineBehavior_NullLogger_ThrowsArgumentNullException()
    {
        var service = Substitute.For<ILawfulBasisService>();
        var extractor = Substitute.For<ILawfulBasisSubjectIdExtractor>();
        var options = Options.Create(new LawfulBasisOptions());

        var act = () => new LawfulBasisValidationPipelineBehavior<TestRequest, TestResponse>(
            service, extractor, options, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void LawfulBasisValidationPipelineBehavior_NullConsentProvider_DoesNotThrow()
    {
        var service = Substitute.For<ILawfulBasisService>();
        var extractor = Substitute.For<ILawfulBasisSubjectIdExtractor>();
        var options = Options.Create(new LawfulBasisOptions());
        var logger = NullLogger<LawfulBasisValidationPipelineBehavior<TestRequest, TestResponse>>.Instance;

        var act = () => new LawfulBasisValidationPipelineBehavior<TestRequest, TestResponse>(
            service, extractor, options, logger, consentProvider: null);

        Should.NotThrow(act);
    }

    #endregion

    #region DefaultLawfulBasisProvider Guards

    [Fact]
    public void DefaultLawfulBasisProvider_NullService_ThrowsArgumentNullException()
    {
        var act = () => new DefaultLawfulBasisProvider(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("service");
    }

    #endregion

    #region LawfulBasisAutoRegistrationHostedService Guards

    [Fact]
    public void LawfulBasisAutoRegistrationHostedService_NullScopeFactory_ThrowsArgumentNullException()
    {
        var descriptor = new LawfulBasisAutoRegistrationDescriptor([], new Dictionary<Type, GDPRLawfulBasis>());
        var logger = NullLogger<LawfulBasisAutoRegistrationHostedService>.Instance;

        var act = () => new LawfulBasisAutoRegistrationHostedService(null!, descriptor, logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("scopeFactory");
    }

    [Fact]
    public void LawfulBasisAutoRegistrationHostedService_NullDescriptor_ThrowsArgumentNullException()
    {
        var scopeFactory = Substitute.For<IServiceScopeFactory>();
        var logger = NullLogger<LawfulBasisAutoRegistrationHostedService>.Instance;

        var act = () => new LawfulBasisAutoRegistrationHostedService(scopeFactory, null!, logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("descriptor");
    }

    [Fact]
    public void LawfulBasisAutoRegistrationHostedService_NullLogger_ThrowsArgumentNullException()
    {
        var scopeFactory = Substitute.For<IServiceScopeFactory>();
        var descriptor = new LawfulBasisAutoRegistrationDescriptor([], new Dictionary<Type, GDPRLawfulBasis>());

        var act = () => new LawfulBasisAutoRegistrationHostedService(scopeFactory, descriptor, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    #region Test Helpers

    /// <summary>
    /// Minimal test request for pipeline behavior guard tests.
    /// </summary>
    private sealed record TestRequest : IRequest<TestResponse>;

    /// <summary>
    /// Minimal test response for pipeline behavior guard tests.
    /// </summary>
    private sealed record TestResponse;

    #endregion
}
