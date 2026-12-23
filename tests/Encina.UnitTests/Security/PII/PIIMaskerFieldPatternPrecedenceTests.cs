using Encina.Security.PII;
using Encina.Security.PII.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Encina.UnitTests.Security.PII;

/// <summary>
/// The sensitive field patterns run after the attribute strategies and win (docs/features/pii-masking.md,
/// order 4 then 5). The post-masking check expects the final value of each property, so a property masked
/// by both must not fail the check, while a property that was not masked still must (#5636).
/// </summary>
public sealed class PIIMaskerFieldPatternPrecedenceTests
{
    private sealed class AttributeAndPatternDto
    {
        [PII(PIIType.CreditCard)]
        public string CreditCard { get; set; } = "4111-1111-1111-1111";

        [PII(PIIType.Email)]
        public string Email { get; set; } = "user@example.com";
    }

    private sealed class PatternOnlyDto
    {
        public string Password { get; set; } = "supersecret";

        [PII(PIIType.Email)]
        public string Email { get; set; } = "user@example.com";
    }

    private sealed class AttributeOnlyDto
    {
        [PII(PIIType.Email)]
        public string Email { get; set; } = "user@example.com";

        public string Name { get; set; } = "visible";
    }

    private sealed class UnmaskedLiteralDto
    {
        // Get-only: the copy keeps the initializer value, which is literally "[REDACTED]" but not because
        // a pattern acted (the name matches no default pattern), so the check must still fail closed.
        [PII(PIIType.Email)]
        public string Contact { get; } = "[REDACTED]";
    }

    private sealed class GetOnlyPatternDto
    {
        // Get-only: the copy keeps the initializer, so the predicted "[REDACTED]" is not met on the copy
        // and masking must fail closed instead of returning the clear value.
        [PII(PIIType.CreditCard)]
        public string CreditCard { get; } = "4111-1111-1111-1111";
    }

    private static PIIMasker CreateSut()
    {
        var sp = new ServiceCollection().BuildServiceProvider();
        return new PIIMasker(Options.Create(new PIIOptions()), Substitute.For<ILogger<PIIMasker>>(), sp);
    }

    [Fact]
    public void MaskObject_AttributeAndFieldPatternOnSameProperty_PatternWinsWithoutThrowing()
    {
        var result = CreateSut().MaskObject(new AttributeAndPatternDto());

        result.CreditCard.ShouldBe("[REDACTED]");
        result.Email.ShouldNotBe("user@example.com");
    }

    [Fact]
    public void MaskForAudit_AttributeAndFieldPatternOnSameProperty_PatternWinsWithoutThrowing()
    {
        var result = CreateSut().MaskForAudit(new AttributeAndPatternDto());

        result.CreditCard.ShouldBe("[REDACTED]");
    }

    [Fact]
    public void MaskObject_FieldPatternOnly_RedactsPatternAndMasksAttribute()
    {
        var result = CreateSut().MaskObject(new PatternOnlyDto());

        result.Password.ShouldBe("[REDACTED]");
        result.Email.ShouldNotBe("user@example.com");
    }

    [Fact]
    public void MaskObject_AttributeOnly_KeepsTheAttributeMask()
    {
        var result = CreateSut().MaskObject(new AttributeOnlyDto());

        result.Email.ShouldNotBe("user@example.com");
        result.Email.ShouldNotBe("[REDACTED]");
        result.Name.ShouldBe("visible");
    }

    [Fact]
    public void MaskObject_GetOnlyPropertyMatchingAFieldPattern_StillThrows()
    {
        Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new GetOnlyPatternDto()));
    }

    [Fact]
    public void MaskForAuditNonGeneric_AttributeAndFieldPatternOnSameProperty_PatternWinsWithoutThrowing()
    {
        // The audit factory passes an object, so it enters through MaskForAudit(object).
        var result = (AttributeAndPatternDto)CreateSut().MaskForAudit((object)new AttributeAndPatternDto());

        result.CreditCard.ShouldBe("[REDACTED]");
        result.Email.ShouldNotBe("user@example.com");
    }

    [Fact]
    public void MaskForAuditNonGeneric_GetOnlyPropertyMatchingAFieldPattern_StillThrows()
    {
        Should.Throw<InvalidOperationException>(
            () => CreateSut().MaskForAudit((object)new GetOnlyPatternDto()));
    }

    [Fact]
    public void MaskForLog_AttributeAndFieldPatternOnSameProperty_PatternWinsWithoutThrowing()
    {
        var result = CreateSut().MaskForLog(new AttributeAndPatternDto());

        result.CreditCard.ShouldBe("[REDACTED]");
    }

    [Fact]
    public void MaskObject_UnmaskedPropertyWhoseValueIsLiterallyRedacted_StillThrows()
    {
        Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new UnmaskedLiteralDto()));
    }
}
