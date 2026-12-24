#pragma warning disable CA2012 // ValueTask instances used in test callbacks
#pragma warning disable CA1822 // Get-only DTO members must stay instance members: the serializer only sees instance properties

using Encina.Security.Audit;
using Encina.Security.PII;
using Encina.Security.PII.Attributes;
using Encina.Security.PII.Internal;
using Encina.Testing.Identity;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Encina.UnitTests.Security.PII;

/// <summary>
/// A member without attribute whose JSON name matches a sensitive field pattern is redacted in the JSON
/// node, but a get-only member is recomputed by its getter on the copy: masking fails closed in every flow
/// instead of returning the clear value (#1834).
/// </summary>
public sealed class PIIFieldPatternGetOnlyFailClosedTests : IDisposable
{
    private const string SecretValue = "reset-sentinel-1834";

    public PIIFieldPatternGetOnlyFailClosedTests() => PIIPropertyScanner.ClearCache();

    public void Dispose() => PIIPropertyScanner.ClearCache();

    private sealed class TokenDto
    {
        public string ResetToken => SecretValue;
    }

    private sealed class TokenWithDecoratedDto
    {
        [PII(PIIType.Email)]
        public string Email { get; set; } = "user@example.com";

        public string ResetToken => SecretValue;
    }

    private sealed class NullTokenDto
    {
        public string? ResetToken => null;
    }

    private sealed class EmptyTokenDto
    {
        public string ResetToken => string.Empty;
    }

    private sealed class SettableTokenDto
    {
        public string ResetToken { get; set; } = SecretValue;
    }

    private sealed record RecordTokenDto(string ResetToken);

    private sealed class BusinessNameDto
    {
        // "ssn" is a substring of "BusinessName": documented false positive of the substring match.
        public string BusinessName => "Acme";
    }

    private sealed class BusinessNameSettableDto
    {
        public string BusinessName { get; set; } = "Acme";
    }

    [PII(PIIType.Custom)]
    private sealed class ClassLevelIndexerDto
    {
        public string Name { get; set; } = "visible";

        public string this[int index] => "indexed";
    }

    private sealed class PrivateSetTokenDto
    {
        public string ResetToken { get; private set; } = SecretValue;
    }

    [Fact]
    public void MaskObject_ClassLevelAttributeWithAnIndexer_IgnoresTheIndexer()
    {
        var result = CreateSut().MaskObject(new ClassLevelIndexerDto());

        result.Name.ShouldNotBe("visible");
    }

    [Fact]
    public void MaskObject_PrivateSetMemberMatchingAPattern_FailsClosedAsDocumented()
    {
        // The deserializer cannot bind a private setter, so the copy cannot hold the redacted value.
        AssertFailsClosed(() => CreateSut().MaskObject(new PrivateSetTokenDto()), nameof(PrivateSetTokenDto.ResetToken));
    }

    private sealed record TokenRequest : IRequest<TokenDto>;

    private static PIIMasker CreateSut() =>
        new(Options.Create(new PIIOptions()), Substitute.For<ILogger<PIIMasker>>(),
            new ServiceCollection().BuildServiceProvider());

    private static void AssertFailsClosed(Action act, string memberName)
    {
        var ex = Should.Throw<InvalidOperationException>(act);

        ex.Message.ShouldContain(memberName);
        ex.Message.ShouldNotContain(SecretValue);
    }

    [Fact]
    public void MaskObject_GetOnlyMemberMatchingAPattern_NoDecoratedMember_FailsClosed()
    {
        AssertFailsClosed(() => CreateSut().MaskObject(new TokenDto()), nameof(TokenDto.ResetToken));
    }

    [Fact]
    public void MaskForLog_GetOnlyMemberMatchingAPattern_NoDecoratedMember_FailsClosed()
    {
        AssertFailsClosed(() => CreateSut().MaskForLog(new TokenDto()), nameof(TokenDto.ResetToken));
    }

    [Fact]
    public void MaskForAudit_GetOnlyMemberMatchingAPattern_NoDecoratedMember_FailsClosed()
    {
        AssertFailsClosed(() => CreateSut().MaskForAudit(new TokenDto()), nameof(TokenDto.ResetToken));
    }

    [Fact]
    public void MaskForAuditNonGeneric_GetOnlyMemberMatchingAPattern_NoDecoratedMember_FailsClosed()
    {
        AssertFailsClosed(() => CreateSut().MaskForAudit((object)new TokenDto()), nameof(TokenDto.ResetToken));
    }

    [Fact]
    public void MaskObject_GetOnlyMemberMatchingAPattern_WithADecoratedMember_FailsClosed()
    {
        AssertFailsClosed(() => CreateSut().MaskObject(new TokenWithDecoratedDto()), nameof(TokenDto.ResetToken));
    }

    [Fact]
    public void MaskForAuditNonGeneric_GetOnlyMemberMatchingAPattern_WithADecoratedMember_FailsClosed()
    {
        AssertFailsClosed(
            () => CreateSut().MaskForAudit((object)new TokenWithDecoratedDto()), nameof(TokenDto.ResetToken));
    }

    [Fact]
    public void MaskForLog_GetOnlyMemberMatchingAPattern_WithADecoratedMember_FailsClosed()
    {
        AssertFailsClosed(() => CreateSut().MaskForLog(new TokenWithDecoratedDto()), nameof(TokenDto.ResetToken));
    }

    [Fact]
    public void MaskObject_GetOnlyMemberWithNullValue_DoesNotFail()
    {
        CreateSut().MaskObject(new NullTokenDto()).ResetToken.ShouldBeNull();
    }

    [Fact]
    public void MaskObject_GetOnlyMemberWithEmptyValue_DoesNotFail()
    {
        CreateSut().MaskObject(new EmptyTokenDto()).ResetToken.ShouldBeEmpty();
    }

    [Fact]
    public void MaskObject_MemberWithASetter_IsRedactedWithoutFailing()
    {
        CreateSut().MaskObject(new SettableTokenDto()).ResetToken.ShouldBe("[REDACTED]");
    }

    [Fact]
    public void MaskObject_RecordParameterMatchingAPattern_IsRedactedWithoutFailing()
    {
        CreateSut().MaskObject(new RecordTokenDto(SecretValue)).ResetToken.ShouldBe("[REDACTED]");
    }

    [Fact]
    public void MaskObject_GetOnlyMemberWhoseNameContainsAShortPattern_FailsClosedAsDocumented()
    {
        // The substring match makes "BusinessName" match "ssn": with a setter it is redacted (existing
        // behavior), get-only it fails closed. Word-boundary matching is tracked separately.
        CreateSut().MaskObject(new BusinessNameSettableDto()).BusinessName.ShouldBe("[REDACTED]");
        Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new BusinessNameDto()));
    }

    [Fact]
    public async Task PipelineBehavior_GetOnlyMemberMatchingAPattern_ReturnsMaskingFailedNotTheResponse()
    {
        var masker = CreateSut();
        var behavior = new PIIMaskingPipelineBehavior<TokenRequest, TokenDto>(
            masker,
            Options.Create(new PIIOptions()),
            NullLogger<PIIMaskingPipelineBehavior<TokenRequest, TokenDto>>.Instance);
        RequestHandlerCallback<TokenDto> next =
            () => ValueTask.FromResult<Either<EncinaError, TokenDto>>(new TokenDto());

        var result = await behavior.Handle(
            new TokenRequest(), TestRequestContext.For(TestIdentity.User("user-1")), next, CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        result.Match(
            Right: _ => throw new InvalidOperationException("Expected Left but got Right"),
            Left: e => e.GetCode().IfNone(string.Empty).ShouldBe(PIIErrors.MaskingFailedCode));
    }

    [Fact]
    public void AuditEntryFactory_GetOnlyMemberMatchingAPattern_ReturnsAuditMaskingFailed()
    {
        var factory = new DefaultOperationAuditEntryFactory(CreateSut(), Options.Create(new OperationAuditOptions()));

        var result = factory.Create(
            new TokenDto(), TestRequestContext.For(TestIdentity.User("user-1")), AuditOutcome.Success, null);

        result.IsLeft.ShouldBeTrue();
        result.Match(
            Right: _ => throw new InvalidOperationException("Expected Left but got Right"),
            Left: e => e.GetCode().IfNone(string.Empty).ShouldBe(OperationAuditErrors.MaskingFailedCode));
    }
}
