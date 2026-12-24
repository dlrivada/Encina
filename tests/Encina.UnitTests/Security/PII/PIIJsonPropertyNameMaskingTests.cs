using System.Text.Json;
using System.Text.Json.Serialization;
using Encina.Security.PII;
using Encina.Security.PII.Attributes;
using Encina.Security.PII.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Encina.UnitTests.Security.PII;

/// <summary>
/// A decorated property is located under the JSON key the serializer used (<c>[JsonPropertyName]</c>
/// first, then the naming policy), and a decorated property that cannot be located or masked fails closed
/// instead of returning its value (#1834).
/// </summary>
public sealed class PIIJsonPropertyNameMaskingTests : IDisposable
{
    private const string EmailValue = "user.sentinel@example.com";
    private const string SecretValue = "secret-sentinel-1834";

    public PIIJsonPropertyNameMaskingTests() => PIIPropertyScanner.ClearCache();

    public void Dispose() => PIIPropertyScanner.ClearCache();

    private sealed class RenamedDto
    {
        [PII(PIIType.Email)]
        [JsonPropertyName("email_address")]
        public string Email { get; set; } = EmailValue;
    }

    private sealed class InitDto
    {
        [PII(PIIType.Email)]
        [JsonPropertyName("email_address")]
        public string Email { get; init; } = EmailValue;
    }

    private sealed record RenamedRecord(
        [property: PII(PIIType.Email)]
        [property: JsonPropertyName("email_address")]
        string Email);

    private class RenamedBase
    {
        [PII(PIIType.Email)]
        [JsonPropertyName("base_email")]
        public string Email { get; set; } = EmailValue;
    }

    private sealed class RenamedDerived : RenamedBase
    {
        public string Other { get; set; } = "visible";
    }

    private class HiddenBase
    {
        [PII(PIIType.Email)]
        [JsonPropertyName("base_email")]
        public string Email { get; set; } = string.Empty;
    }

    private sealed class HiddenDerived : HiddenBase
    {
        [PII(PIIType.Email)]
        [JsonPropertyName("derived_email")]
        public new string Email { get; set; } = EmailValue;
    }

    private sealed class PatternByJsonKeyDto
    {
        // The CLR name matches the default "secret" pattern, the JSON key does not: the strategy applies.
        [PII(PIIType.Phone)]
        [JsonPropertyName("tel")]
        public string SecretPhone { get; set; } = "+1 555 123 4567";
    }

    private sealed class PatternOnJsonKeyDto
    {
        // The CLR name matches no pattern, the JSON key does: the pattern wins and redacts.
        [PII(PIIType.Email)]
        [JsonPropertyName("password_hint")]
        public string Hint { get; set; } = EmailValue;
    }

    private sealed class RenamedGetOnlyDto
    {
        [PII(PIIType.Email)]
        [JsonPropertyName("email_address")]
        public string Email { get; } = EmailValue;
    }

    private sealed class IgnoredSettableDto
    {
        [PII(PIIType.Email)]
        [JsonIgnore]
        public string? Email { get; set; }
    }

    private sealed class IgnoredComputedDto
    {
        private readonly string _secret = SecretValue;

        [PII(PIIType.Custom)]
        [JsonIgnore]
        public string Computed => _secret;
    }

    private sealed class IgnoredWithInitializerDto
    {
        [PII(PIIType.Email)]
        [JsonIgnore]
        public string Email { get; set; } = EmailValue;

        public string Name { get; set; } = "visible";
    }

    private sealed class LogOnlyRenamedDto
    {
        [MaskInLogs]
        [JsonPropertyName("email_address")]
        public string Email { get; set; } = EmailValue;
    }

    private sealed class ObjectWritingConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return document.RootElement.GetProperty("v").GetString();
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("v", value);
            writer.WriteEndObject();
        }
    }

    private sealed class ConverterDto
    {
        [PII(PIIType.Email)]
        [JsonConverter(typeof(ObjectWritingConverter))]
        public string Email { get; set; } = EmailValue;
    }

    private sealed class WholeTypeConverter : JsonConverter<TypeConverterDto>
    {
        public override TypeConverterDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new TypeConverterDto { Email = document.RootElement.GetProperty("Email").GetString() };
        }

        public override void Write(Utf8JsonWriter writer, TypeConverterDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("Email", value.Email);
            writer.WriteEndObject();
        }
    }

    [JsonConverter(typeof(WholeTypeConverter))]
    private sealed class TypeConverterDto
    {
        [PII(PIIType.Email)]
        public string? Email { get; set; } = EmailValue;
    }

    private static PIIMasker CreateSut() =>
        new(Options.Create(new PIIOptions()), Substitute.For<ILogger<PIIMasker>>(),
            new ServiceCollection().BuildServiceProvider());

    private static void AssertMasked(string? actual)
    {
        actual.ShouldNotBeNull();
        actual.ShouldNotBe(EmailValue);
        actual.ShouldNotBeEmpty();
    }

    [Fact]
    public void MaskObject_PIIWithJsonPropertyName_IsMaskedAndTheOriginalIsUntouched()
    {
        var original = new RenamedDto();

        var result = CreateSut().MaskObject(original);

        AssertMasked(result.Email);
        original.Email.ShouldBe(EmailValue);
    }

    [Fact]
    public void MaskForAudit_PIIWithJsonPropertyName_IsMasked()
    {
        AssertMasked(CreateSut().MaskForAudit(new RenamedDto()).Email);
    }

    [Fact]
    public void MaskForAuditNonGeneric_PIIWithJsonPropertyName_IsMasked()
    {
        var result = (RenamedDto)CreateSut().MaskForAudit((object)new RenamedDto());

        AssertMasked(result.Email);
    }

    [Fact]
    public void MaskForLog_PIIWithJsonPropertyName_IsMasked()
    {
        AssertMasked(CreateSut().MaskForLog(new RenamedDto()).Email);
    }

    [Fact]
    public void MaskForLog_MaskInLogsWithJsonPropertyName_IsMasked()
    {
        AssertMasked(CreateSut().MaskForLog(new LogOnlyRenamedDto()).Email);
    }

    [Fact]
    public void MaskObject_MaskInLogsWithJsonPropertyName_IsLeftAloneOutsideTheLogContext()
    {
        CreateSut().MaskObject(new LogOnlyRenamedDto()).Email.ShouldBe(EmailValue);
    }

    [Fact]
    public void MaskObject_InitPropertyWithJsonPropertyName_IsMasked()
    {
        AssertMasked(CreateSut().MaskObject(new InitDto()).Email);
    }

    [Fact]
    public void MaskObject_RecordParameterWithJsonPropertyName_IsMasked()
    {
        AssertMasked(CreateSut().MaskObject(new RenamedRecord(EmailValue)).Email);
    }

    [Fact]
    public void MaskObject_InheritedPropertyWithJsonPropertyName_IsMasked()
    {
        AssertMasked(CreateSut().MaskObject(new RenamedDerived()).Email);
    }

    [Fact]
    public void MaskObject_HiddenPropertyWithJsonPropertyName_MasksTheMemberTheSerializerWrote()
    {
        var result = CreateSut().MaskObject(new HiddenDerived());

        AssertMasked(result.Email);
    }

    [Fact]
    public void MaskObject_MemberHiddenWithNewAndBothHoldAValue_MasksBothMembers()
    {
        var original = new HiddenDerived();
        ((HiddenBase)original).Email = EmailValue;

        var result = CreateSut().MaskObject(original);

        AssertMasked(result.Email);
        AssertMasked(((HiddenBase)result).Email);
    }

    [Fact]
    public void MaskObject_TypeWithItsOwnConverterAndDeclaredAsObject_FailsClosed()
    {
        Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject<object>(new TypeConverterDto()));
    }

    [Fact]
    public void MaskObject_PropertyConverterThatWritesAnObjectAndDeclaredAsObject_FailsClosed()
    {
        Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject<object>(new ConverterDto()));
    }

    [Fact]
    public void MaskObject_JsonKeyDoesNotMatchAPattern_AppliesTheAttributeStrategy()
    {
        var result = CreateSut().MaskObject(new PatternByJsonKeyDto());

        result.SecretPhone.ShouldNotBe("[REDACTED]");
        result.SecretPhone.ShouldNotBe("+1 555 123 4567");
    }

    [Fact]
    public void MaskObject_JsonKeyMatchesAPattern_RedactsTheProperty()
    {
        CreateSut().MaskObject(new PatternOnJsonKeyDto()).Hint.ShouldBe("[REDACTED]");
    }

    [Fact]
    public void MaskObject_GetOnlyPIIWithJsonPropertyName_FailsClosedWithoutTheValue()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new RenamedGetOnlyDto()));

        ex.Message.ShouldContain(nameof(RenamedGetOnlyDto.Email));
        ex.Message.ShouldContain(nameof(RenamedGetOnlyDto));
        ex.Message.ShouldNotContain(EmailValue);
    }

    [Fact]
    public void MaskForAuditNonGeneric_GetOnlyPIIWithJsonPropertyName_FailsClosed()
    {
        Should.Throw<InvalidOperationException>(
            () => CreateSut().MaskForAudit((object)new RenamedGetOnlyDto()));
    }

    [Fact]
    public void MaskObject_PIIJsonIgnoreWithSetter_YieldsAnEmptyCopyAndDoesNotFail()
    {
        var result = CreateSut().MaskObject(new IgnoredSettableDto { Email = EmailValue });

        result.Email.ShouldBeNull();
    }

    [Fact]
    public void MaskObject_PIIJsonIgnoreComputedFromASecret_FailsClosedWithoutTheValue()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new IgnoredComputedDto()));

        ex.Message.ShouldContain(nameof(IgnoredComputedDto.Computed));
        ex.Message.ShouldNotContain(SecretValue);
    }

    [Fact]
    public void MaskObject_PIIJsonIgnoreWithNonEmptyInitializer_FailsClosedAsDocumented()
    {
        // Accepted cost: an unlocated property whose copy holds a non-empty default cannot be told apart
        // from one that was not masked, so it fails (docs/features/pii-masking.md).
        Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new IgnoredWithInitializerDto()));
    }

    [Fact]
    public void MaskObject_ConverterThatWritesAnObject_FailsClosedWithoutTheValue()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new ConverterDto()));

        ex.Message.ShouldContain(nameof(ConverterDto.Email));
        ex.Message.ShouldNotContain(EmailValue);
    }

    [Fact]
    public void MaskForLog_ConverterThatWritesAnObject_FailsClosed()
    {
        Should.Throw<InvalidOperationException>(() => CreateSut().MaskForLog(new ConverterDto()));
    }
}
