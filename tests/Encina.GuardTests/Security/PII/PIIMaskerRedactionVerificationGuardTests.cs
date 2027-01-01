#pragma warning disable CA1051 // Public fields are the subject of these tests: the serializer includes them with [JsonInclude]
#pragma warning disable CA1822 // Get-only DTO members must stay instance members: the serializer only sees instance properties

using System.Text.Json;
using System.Text.Json.Serialization;
using Encina.Security.PII;

namespace Encina.GuardTests.Security.PII;

/// <summary>
/// Fail-closed verification of a field-pattern redaction on the copy: a type with its own
/// <c>JsonConverter</c> and a public <c>readonly</c> field included with <c>[JsonInclude]</c> make
/// masking throw, naming the type and the member, never a value (#5861).
/// </summary>
public sealed class PIIMaskerRedactionVerificationGuardTests
{
    private const string SecretValue = "guard-sentinel-5861";

    [JsonConverter(typeof(RecomputingConverter))]
    private sealed class ConverterDto
    {
        public string Password => SecretValue;
    }

    private sealed class RecomputingConverter : JsonConverter<ConverterDto>
    {
        public override ConverterDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new ConverterDto();
        }

        public override void Write(Utf8JsonWriter writer, ConverterDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("Password", value.Password);
            writer.WriteEndObject();
        }
    }

    private sealed class ReadonlyFieldDto
    {
        [JsonInclude]
        public readonly string Token = SecretValue;
    }

    private static PIIMasker CreateSut() =>
        new(Options.Create(new PIIOptions()), Substitute.For<ILogger<PIIMasker>>(), new ServiceCollection().BuildServiceProvider());

    [Fact]
    public void MaskObject_ConverterTypeMemberMatchingAPattern_FailsClosedWithoutTheValue()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskObject(new ConverterDto()));

        ex.Message.ShouldContain(nameof(ConverterDto));
        ex.Message.ShouldNotContain("Password");
        ex.Message.ShouldNotContain(SecretValue);
    }

    [Fact]
    public void MaskForAudit_ReadonlyIncludedFieldMatchingAPattern_FailsClosedWithoutTheValue()
    {
        var ex = Should.Throw<InvalidOperationException>(() => CreateSut().MaskForAudit(new ReadonlyFieldDto()));

        ex.Message.ShouldContain(nameof(ReadonlyFieldDto));
        ex.Message.ShouldContain("Token");
        ex.Message.ShouldNotContain(SecretValue);
    }
}
