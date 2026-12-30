using Encina.Security.PII;
using Encina.Security.PII.Attributes;
using Encina.Security.PII.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Encina.UnitTests.Security.PII;

/// <summary>
/// Precedence between the attributes of a member and the members it hides: [PII] and [SensitiveData]
/// win over [MaskInLogs] over the whole hiding chain, the member itself included (#5860).
/// </summary>
public sealed class PIIHiddenMemberPrecedenceTests : IDisposable
{
    private const string EmailValue = "user.sentinel@example.com";

    public PIIHiddenMemberPrecedenceTests() => PIIPropertyScanner.ClearCache();

    public void Dispose() => PIIPropertyScanner.ClearCache();

    private class PiiBase
    {
        [PII(PIIType.Email)]
        public string Email { get; set; } = string.Empty;
    }

    private sealed class LogOnlyOverPiiString : PiiBase
    {
        [MaskInLogs]
        public new string Email { get; set; } = EmailValue;
    }

    private sealed class LogOnlyOverPiiNonString : PiiBase
    {
        [MaskInLogs]
        public new int Email { get; set; } = 1;
    }

    private class LogOnlyMiddle : PiiBase
    {
        [MaskInLogs]
        public new string Email { get; set; } = string.Empty;
    }

    private sealed class PlainLeafOverLogOnlyMiddle : LogOnlyMiddle
    {
        public new string Email { get; set; } = EmailValue;
    }

    private sealed class LogOnlyLeafOverLogOnlyMiddle : LogOnlyMiddle
    {
        [MaskInLogs]
        public new string Email { get; set; } = EmailValue;
    }

    private class SensitiveBase
    {
        [SensitiveData]
        public string Secret { get; set; } = string.Empty;
    }

    private sealed class LogOnlyOverSensitive : SensitiveBase
    {
        [MaskInLogs]
        public new string Secret { get; set; } = "secret-sentinel-value";
    }

    private class ProtectedPiiBase
    {
        [PII(PIIType.Email)]
        protected string Email { get; set; } = string.Empty;
    }

    private sealed class PlainOverProtected : ProtectedPiiBase
    {
        public new string Email { get; set; } = EmailValue;
    }

    private class InternalPiiBase
    {
        [PII(PIIType.Email)]
        internal string Email { get; set; } = string.Empty;
    }

    private sealed class PlainOverInternal : InternalPiiBase
    {
        public new string Email { get; set; } = EmailValue;
    }

    [PII(PIIType.CreditCard)]
    private sealed class ClassLevelOverInherited : PiiBase
    {
        public new string Email { get; set; } = EmailValue;
    }

    private sealed class ForwardingToBase : PiiBase
    {
        public new string Email => base.Email;
    }

    private static PIIMasker CreateSut() =>
        new(Options.Create(new PIIOptions()), Substitute.For<ILogger<PIIMasker>>(),
            new ServiceCollection().BuildServiceProvider());

    private static string EmailMasked => CreateSut().Mask(EmailValue, PIIType.Email);

    [Fact]
    public void MaskObject_LogOnlyMemberHidingAPiiString_MasksInTheResponseContext()
    {
        CreateSut().MaskObject(new LogOnlyOverPiiString()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskForAudit_LogOnlyMemberHidingAPiiString_MasksInTheAuditContext()
    {
        CreateSut().MaskForAudit(new LogOnlyOverPiiString()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskForAudit_ObjectOverloadLogOnlyMemberHidingAPiiString_DoesNotLeakTheValue()
    {
        var result = CreateSut().MaskForAudit((object)new LogOnlyOverPiiString());

        result.ToString().ShouldNotBeNull();
        System.Text.Json.JsonSerializer.Serialize(result, result.GetType()).ShouldNotContain(EmailValue);
    }

    [Fact]
    public void MaskForLog_LogOnlyMemberHidingAPiiString_MasksInTheLogContext()
    {
        CreateSut().MaskForLog(new LogOnlyOverPiiString()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskObject_LogOnlyMemberHidingAPiiNonString_FailsClosedNamingPii()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new LogOnlyOverPiiNonString()));

        ex.Message.ShouldContain("[PII]");
        ex.Message.ShouldNotContain("MaskInLogs");
    }

    [Fact]
    public void MaskForAudit_LogOnlyMemberHidingAPiiNonString_FailsClosedNamingPii()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskForAudit(new LogOnlyOverPiiNonString()));

        ex.Message.ShouldContain("[PII]");
    }

    [Fact]
    public void MaskForLog_LogOnlyMemberHidingAPiiNonString_FailsClosedNamingPii()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskForLog(new LogOnlyOverPiiNonString()));

        ex.Message.ShouldContain("[PII]");
        ex.Message.ShouldNotContain("MaskInLogs");
    }

    [Fact]
    public void MaskObject_PlainLeafOverLogOnlyMiddleOverPii_MasksInTheResponseContext()
    {
        CreateSut().MaskObject(new PlainLeafOverLogOnlyMiddle()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskForAudit_PlainLeafOverLogOnlyMiddleOverPii_MasksInTheAuditContext()
    {
        CreateSut().MaskForAudit(new PlainLeafOverLogOnlyMiddle()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskForLog_PlainLeafOverLogOnlyMiddleOverPii_MasksInTheLogContext()
    {
        CreateSut().MaskForLog(new PlainLeafOverLogOnlyMiddle()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskObject_LogOnlyLeafOverLogOnlyMiddleOverPii_MasksInTheResponseContext()
    {
        CreateSut().MaskObject(new LogOnlyLeafOverLogOnlyMiddle()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskForAudit_LogOnlyOverSensitiveData_MasksInTheAuditContext()
    {
        CreateSut().MaskForAudit(new LogOnlyOverSensitive()).Secret.ShouldNotBe("secret-sentinel-value");
    }

    [Fact]
    public void MaskObject_LogOnlyOverSensitiveData_MasksInTheResponseContext()
    {
        CreateSut().MaskObject(new LogOnlyOverSensitive()).Secret.ShouldNotBe("secret-sentinel-value");
    }

    [Fact]
    public void MaskForLog_LogOnlyOverSensitiveData_MasksInTheLogContext()
    {
        CreateSut().MaskForLog(new LogOnlyOverSensitive()).Secret.ShouldNotBe("secret-sentinel-value");
    }

    [Fact]
    public void MaskObject_MemberHidingAProtectedDecoratedMember_InheritsTheTreatment()
    {
        CreateSut().MaskObject(new PlainOverProtected()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskObject_MemberHidingAnInternalDecoratedMember_InheritsTheTreatment()
    {
        CreateSut().MaskObject(new PlainOverInternal()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskForAudit_MemberHidingAnInternalDecoratedMember_InheritsTheTreatment()
    {
        CreateSut().MaskForAudit(new PlainOverInternal()).Email.ShouldBe(EmailMasked);
    }

    [Fact]
    public void MaskObject_InheritedAttributeAndDerivedClassLevelAttribute_InheritedAttributeWins()
    {
        var sut = CreateSut();

        var result = sut.MaskObject(new ClassLevelOverInherited());

        result.Email.ShouldBe(EmailMasked);
        result.Email.ShouldNotBe(sut.Mask(EmailValue, PIIType.CreditCard));
    }

    [Fact]
    public void MaskObject_GetOnlyMemberForwardingToBase_FailsInsteadOfMasking()
    {
        var input = new ForwardingToBase();
        ((PiiBase)input).Email = EmailValue;

        Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(input));
    }
}
