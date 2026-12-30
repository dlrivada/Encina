using Encina.Security.PII;
using Encina.Security.PII.Attributes;
using Encina.Security.PII.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Encina.UnitTests.Security.PII;

/// <summary>
/// A member that hides a decorated member of the same name inherits the treatment of the hidden member
/// unless it carries an attribute of its own (#1834).
/// </summary>
public sealed class PIIHiddenMemberTreatmentTests : IDisposable
{
    private const string EmailValue = "user.sentinel@example.com";

    public PIIHiddenMemberTreatmentTests() => PIIPropertyScanner.ClearCache();

    public void Dispose() => PIIPropertyScanner.ClearCache();

    private class DecoratedBase
    {
        [PII(PIIType.Email)]
        public string Email { get; set; } = string.Empty;
    }

    private sealed class PlainShadow : DecoratedBase
    {
        public new string Email { get; set; } = EmailValue;
    }

    private class PlainMiddle : DecoratedBase
    {
        public new string Email { get; set; } = string.Empty;
    }

    private sealed class PlainGrandchild : PlainMiddle
    {
        public new string Email { get; set; } = EmailValue;
    }

    private sealed class NonStringShadow : DecoratedBase
    {
        public new int Email { get; set; } = 1;
    }

    private class SensitiveBase
    {
        [SensitiveData]
        public string Secret { get; set; } = string.Empty;
    }

    private sealed class NonStringSensitiveShadow : SensitiveBase
    {
        public new int Secret { get; set; } = 1;
    }

    private sealed class OwnAttributeShadow : DecoratedBase
    {
        [PII(PIIType.CreditCard)]
        public new string Email { get; set; } = "4111111111111111";
    }

    private static PIIMasker CreateSut() =>
        new(Options.Create(new PIIOptions()), Substitute.For<ILogger<PIIMasker>>(),
            new ServiceCollection().BuildServiceProvider());

    [Fact]
    public void MaskObject_MemberHidingADecoratedMember_InheritsTheTreatmentOfTheHiddenMember()
    {
        var sut = CreateSut();

        var result = sut.MaskObject(new PlainShadow());

        result.Email.ShouldBe(sut.Mask(EmailValue, PIIType.Email));
        result.Email.ShouldNotBe(EmailValue);
    }

    [Fact]
    public void MaskForLog_MemberHidingADecoratedMember_InheritsTheTreatmentOfTheHiddenMember()
    {
        var sut = CreateSut();

        var result = sut.MaskForLog(new PlainShadow());

        result.Email.ShouldBe(sut.Mask(EmailValue, PIIType.Email));
        result.Email.ShouldNotBe(EmailValue);
    }

    [Fact]
    public void MaskObject_MemberHidingTwiceAcrossTheHierarchy_InheritsTheTreatmentOfTheHiddenMember()
    {
        var sut = CreateSut();

        var result = sut.MaskObject(new PlainGrandchild());

        result.Email.ShouldBe(sut.Mask(EmailValue, PIIType.Email));
        result.Email.ShouldNotBe(EmailValue);
    }

    [Fact]
    public void MaskObject_NonStringMemberHidingADecoratedStringMember_FailsClosed()
    {
        Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new NonStringShadow()));
    }

    [Fact]
    public void MaskObject_NonStringMemberHidingAPIIMember_NamesTheAttributeThatApplies()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new NonStringShadow()));

        ex.Message.ShouldContain("'Email'");
        ex.Message.ShouldContain(nameof(NonStringShadow));
        ex.Message.ShouldContain("[PII]");
        ex.Message.ShouldNotContain("SensitiveData");
    }

    [Fact]
    public void MaskObject_NonStringMemberHidingASensitiveDataMember_NamesTheAttributeThatApplies()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new NonStringSensitiveShadow()));

        ex.Message.ShouldContain("[SensitiveData]");
        ex.Message.ShouldNotContain("[PII]");
    }

    [Fact]
    public void MaskObject_MemberHidingADecoratedMemberWithItsOwnAttribute_UsesItsOwnAttribute()
    {
        var result = CreateSut().MaskObject(new OwnAttributeShadow());

        // The credit card strategy keeps the last four digits; the email strategy would keep the domain.
        result.Email.ShouldEndWith("1111");
        result.Email.ShouldNotContain("@");
    }
}
