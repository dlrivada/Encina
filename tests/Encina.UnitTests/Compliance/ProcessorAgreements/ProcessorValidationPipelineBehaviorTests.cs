#pragma warning disable CA2012

using Encina.Compliance.ProcessorAgreements;
using Encina.Compliance.ProcessorAgreements.Abstractions;
using Encina.Compliance.ProcessorAgreements.Model;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.ProcessorAgreements;

/// <summary>
/// Unit tests for <see cref="ProcessorValidationPipelineBehavior{TRequest, TResponse}"/>.
/// </summary>
public class ProcessorValidationPipelineBehaviorTests
{
    private static readonly Guid TestProcessorGuid = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private readonly IDPAService _dpaService = Substitute.For<IDPAService>();
    private readonly IRequestContext _context = Substitute.For<IRequestContext>();

    [RequiresProcessor(ProcessorId = "00000000-0000-0000-0000-000000000001")]
    private sealed record TestCommandWithProcessor : ICommand<string>;

    [RequiresProcessor(ProcessorId = "not-a-guid")]
    private sealed record TestCommandWithBadProcessorId : ICommand<string>;

    private sealed record TestCommandWithoutProcessor : ICommand<string>;

    #region Helpers

    private ProcessorValidationPipelineBehavior<TRequest, TResponse> CreateSut<TRequest, TResponse>(
        ProcessorAgreementOptions? options = null)
        where TRequest : IRequest<TResponse>
    {
        var opts = Options.Create(options ?? new ProcessorAgreementOptions());
        return new ProcessorValidationPipelineBehavior<TRequest, TResponse>(
            _dpaService, opts,
            NullLogger<ProcessorValidationPipelineBehavior<TRequest, TResponse>>.Instance);
    }

    private static RequestHandlerCallback<string> SuccessNext() =>
        () => ValueTask.FromResult<Either<EncinaError, string>>(Right<EncinaError, string>("handler-result"));

    private void SetupHasValidDPA(bool isValid) =>
        _dpaService.HasValidDPAAsync(TestProcessorGuid, Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, bool>(isValid)));

    private void SetupHasValidDPAError(EncinaError error) =>
        _dpaService.HasValidDPAAsync(TestProcessorGuid, Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Left<EncinaError, bool>(error)));

    private void SetupValidateDPAAsync() =>
        _dpaService.ValidateDPAAsync(TestProcessorGuid, Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, DPAValidationResult>(new DPAValidationResult
            {
                ProcessorId = TestProcessorGuid.ToString(),
                IsValid = false,
                MissingTerms = [],
                Warnings = ["No active DPA"],
                ValidatedAtUtc = DateTimeOffset.UtcNow
            })));

    #endregion

    [Fact]
    public async Task Handle_DisabledMode_SkipsValidation()
    {
        // Arrange
        var options = new ProcessorAgreementOptions
        {
            EnforcementMode = ProcessorAgreementEnforcementMode.Disabled
        };
        var sut = CreateSut<TestCommandWithProcessor, string>(options);
        var nextCalled = false;
        RequestHandlerCallback<string> next = () =>
        {
            nextCalled = true;
            return ValueTask.FromResult<Either<EncinaError, string>>(Right<EncinaError, string>("handler-result"));
        };

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, next, CancellationToken.None);

        // Assert
        nextCalled.ShouldBeTrue();
        result.IsRight.ShouldBeTrue();
        ((string)result).ShouldBe("handler-result");
        await _dpaService.DidNotReceive().HasValidDPAAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NoAttribute_SkipsValidation()
    {
        // Arrange
        var sut = CreateSut<TestCommandWithoutProcessor, string>();
        var nextCalled = false;
        RequestHandlerCallback<string> next = () =>
        {
            nextCalled = true;
            return ValueTask.FromResult<Either<EncinaError, string>>(Right<EncinaError, string>("handler-result"));
        };

        // Act
        var result = await sut.Handle(new TestCommandWithoutProcessor(), _context, next, CancellationToken.None);

        // Assert
        nextCalled.ShouldBeTrue();
        result.IsRight.ShouldBeTrue();
        await _dpaService.DidNotReceive().HasValidDPAAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_BlockMode_ValidDPA_CallsNextStep()
    {
        // Arrange
        var options = new ProcessorAgreementOptions
        {
            EnforcementMode = ProcessorAgreementEnforcementMode.Block
        };
        var sut = CreateSut<TestCommandWithProcessor, string>(options);
        SetupHasValidDPA(true);

        var nextCalled = false;
        RequestHandlerCallback<string> next = () =>
        {
            nextCalled = true;
            return ValueTask.FromResult<Either<EncinaError, string>>(Right<EncinaError, string>("handler-result"));
        };

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, next, CancellationToken.None);

        // Assert
        nextCalled.ShouldBeTrue();
        result.IsRight.ShouldBeTrue();
        ((string)result).ShouldBe("handler-result");
    }

    [Fact]
    public async Task Handle_BlockMode_InvalidDPA_ReturnsError()
    {
        // Arrange
        var options = new ProcessorAgreementOptions
        {
            EnforcementMode = ProcessorAgreementEnforcementMode.Block
        };
        var sut = CreateSut<TestCommandWithProcessor, string>(options);
        SetupHasValidDPA(false);
        SetupValidateDPAAsync();

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    [Theory]
    [InlineData(DPAStatus.Active, -1)]
    [InlineData(DPAStatus.PendingRenewal, 0)]
    [InlineData(DPAStatus.Expired, 30)]
    public async Task Handle_BlockMode_ExpiredDPAWithMissingTerms_ReportsExpiredWithItsExpiryDate(
        DPAStatus status, int expiresInDays)
    {
        // Arrange
        var now = new DateTimeOffset(2026, 3, 25, 12, 0, 0, TimeSpan.Zero);
        var expiresAtUtc = now.AddDays(expiresInDays);
        var sut = CreateSut<TestCommandWithProcessor, string>(
            new ProcessorAgreementOptions { EnforcementMode = ProcessorAgreementEnforcementMode.Block });
        SetupHasValidDPA(false);
        SetupValidation(status, now, expiresAtUtc);

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        var error = result.Match(Right: _ => throw new InvalidOperationException("Right"), Left: e => e);
        error.GetCode().IfNone("").ShouldBe(ProcessorAgreementErrors.DPAExpiredCode);
        error.GetDetails()["expiredAtUtc"].ShouldBe(expiresAtUtc);
    }

    [Fact]
    public async Task Handle_BlockMode_ExpiredStatusWithoutADate_ReportsTheValidationTime()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 3, 25, 12, 0, 0, TimeSpan.Zero);
        var sut = CreateSut<TestCommandWithProcessor, string>(
            new ProcessorAgreementOptions { EnforcementMode = ProcessorAgreementEnforcementMode.Block });
        SetupHasValidDPA(false);
        SetupValidation(DPAStatus.Expired, now, expiresAtUtc: null);

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        var error = result.Match(Right: _ => throw new InvalidOperationException("Right"), Left: e => e);
        error.GetDetails()["expiredAtUtc"].ShouldBe(now);
    }

    [Fact]
    public async Task Handle_BlockMode_IncompleteDPAExpiringInHours_ReportsIncompleteNotExpired()
    {
        // Arrange: less than a day left truncates DaysUntilExpiration to 0, which is not expiry
        var now = new DateTimeOffset(2026, 3, 25, 12, 0, 0, TimeSpan.Zero);
        var sut = CreateSut<TestCommandWithProcessor, string>(
            new ProcessorAgreementOptions { EnforcementMode = ProcessorAgreementEnforcementMode.Block });
        SetupHasValidDPA(false);
        SetupValidation(DPAStatus.Active, now, now.AddHours(12));

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone(""))
            .ShouldBe(ProcessorAgreementErrors.DPAIncompleteCode);
    }

    [Fact]
    public async Task Handle_BlockMode_DetailedValidationFails_ReturnsThatError()
    {
        // Arrange
        var sut = CreateSut<TestCommandWithProcessor, string>(
            new ProcessorAgreementOptions { EnforcementMode = ProcessorAgreementEnforcementMode.Block });
        SetupHasValidDPA(false);
        _dpaService.ValidateDPAAsync(TestProcessorGuid, Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Left<EncinaError, DPAValidationResult>(EncinaErrors.Create("store.down", "down"))));

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        result.Match(Right: _ => "", Left: e => e.GetCode().IfNone("")).ShouldBe("store.down");
    }

    [Theory]
    [InlineData("SCCs missing", "SCCs missing")]
    [InlineData(null, "DPA validation failed")]
    public async Task Handle_BlockMode_InvalidForNoKnownCause_ReportsValidationFailed(string? warning, string expectedText)
    {
        // Arrange
        var sut = CreateSut<TestCommandWithProcessor, string>(
            new ProcessorAgreementOptions { EnforcementMode = ProcessorAgreementEnforcementMode.Block });
        SetupHasValidDPA(false);
        _dpaService.ValidateDPAAsync(TestProcessorGuid, Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, DPAValidationResult>(new DPAValidationResult
            {
                ProcessorId = TestProcessorGuid.ToString(),
                DPAId = "dpa-1",
                IsValid = false,
                Status = DPAStatus.Active,
                MissingTerms = [],
                Warnings = warning is null ? [] : [warning],
                ValidatedAtUtc = DateTimeOffset.UnixEpoch
            })));

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        var error = result.Match(Right: _ => throw new InvalidOperationException("Right"), Left: e => e);
        error.GetCode().IfNone("").ShouldBe(ProcessorAgreementErrors.ValidationFailedCode);
        error.GetCategory().ShouldBe(ErrorCategory.Forbidden);
        error.Message.ShouldContain(expectedText);
    }

    [Theory]
    [InlineData(ProcessorAgreementEnforcementMode.Block)]
    [InlineData(ProcessorAgreementEnforcementMode.Warn)]
    public async Task Handle_InvalidProcessorGuid_ReportsInvalidProcessorReference(
        ProcessorAgreementEnforcementMode mode)
    {
        // Arrange
        var sut = CreateSut<TestCommandWithBadProcessorId, string>(
            new ProcessorAgreementOptions { EnforcementMode = mode });

        // Act
        var result = await sut.Handle(new TestCommandWithBadProcessorId(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        var error = result.Match(Right: _ => throw new InvalidOperationException("Right"), Left: e => e);
        error.GetCode().IfNone("").ShouldBe(ProcessorAgreementErrors.InvalidProcessorReferenceCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        error.Message.ShouldContain("not-a-guid");
        await _dpaService.DidNotReceive().HasValidDPAAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    private void SetupValidation(DPAStatus status, DateTimeOffset now, DateTimeOffset? expiresAtUtc) =>
        _dpaService.ValidateDPAAsync(TestProcessorGuid, Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, DPAValidationResult>(new DPAValidationResult
            {
                ProcessorId = TestProcessorGuid.ToString(),
                DPAId = "dpa-1",
                IsValid = false,
                Status = status,
                MissingTerms = ["AuditRights"],
                Warnings = [],
                DaysUntilExpiration = expiresAtUtc is { } date ? (int)(date - now).TotalDays : null,
                ExpiresAtUtc = expiresAtUtc,
                ValidatedAtUtc = now
            })));

    [Fact]
    public async Task Handle_WarnMode_InvalidDPA_CallsNextStep()
    {
        // Arrange
        var options = new ProcessorAgreementOptions
        {
            EnforcementMode = ProcessorAgreementEnforcementMode.Warn
        };
        var sut = CreateSut<TestCommandWithProcessor, string>(options);
        SetupHasValidDPA(false);

        var nextCalled = false;
        RequestHandlerCallback<string> next = () =>
        {
            nextCalled = true;
            return ValueTask.FromResult<Either<EncinaError, string>>(Right<EncinaError, string>("handler-result"));
        };

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, next, CancellationToken.None);

        // Assert
        nextCalled.ShouldBeTrue();
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_BlockMode_ValidatorError_ReturnsError()
    {
        // Arrange
        var options = new ProcessorAgreementOptions
        {
            EnforcementMode = ProcessorAgreementEnforcementMode.Block
        };
        var sut = CreateSut<TestCommandWithProcessor, string>(options);
        var serviceError = EncinaError.New("Validator infrastructure error");
        SetupHasValidDPAError(serviceError);

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldBe("Validator infrastructure error");
    }

    [Fact]
    public async Task Handle_WarnMode_ValidatorError_CallsNextStep()
    {
        // Arrange
        var options = new ProcessorAgreementOptions
        {
            EnforcementMode = ProcessorAgreementEnforcementMode.Warn
        };
        var sut = CreateSut<TestCommandWithProcessor, string>(options);
        var serviceError = EncinaError.New("Validator infrastructure error");
        SetupHasValidDPAError(serviceError);

        var nextCalled = false;
        RequestHandlerCallback<string> next = () =>
        {
            nextCalled = true;
            return ValueTask.FromResult<Either<EncinaError, string>>(Right<EncinaError, string>("handler-result"));
        };

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, next, CancellationToken.None);

        // Assert
        nextCalled.ShouldBeTrue();
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_BlockMode_Exception_ReturnsError()
    {
        // Arrange
        var options = new ProcessorAgreementOptions
        {
            EnforcementMode = ProcessorAgreementEnforcementMode.Block
        };
        var sut = CreateSut<TestCommandWithProcessor, string>(options);
        _dpaService.HasValidDPAAsync(TestProcessorGuid, Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("Connection failed"));

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, SuccessNext(), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldContain("Connection failed");
    }

    [Fact]
    public async Task Handle_WarnMode_Exception_CallsNextStep()
    {
        // Arrange
        var options = new ProcessorAgreementOptions
        {
            EnforcementMode = ProcessorAgreementEnforcementMode.Warn
        };
        var sut = CreateSut<TestCommandWithProcessor, string>(options);
        _dpaService.HasValidDPAAsync(TestProcessorGuid, Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("Connection failed"));

        var nextCalled = false;
        RequestHandlerCallback<string> next = () =>
        {
            nextCalled = true;
            return ValueTask.FromResult<Either<EncinaError, string>>(Right<EncinaError, string>("handler-result"));
        };

        // Act
        var result = await sut.Handle(new TestCommandWithProcessor(), _context, next, CancellationToken.None);

        // Assert
        nextCalled.ShouldBeTrue();
        result.IsRight.ShouldBeTrue();
    }
}
