#pragma warning disable CA1051 // Public fields are the subject of these tests: the serializer includes them with [JsonInclude]
#pragma warning disable CA1822 // Get-only DTO members must stay instance members: the serializer only sees instance properties
#pragma warning disable CA1819 // Arrays as properties are the subject of these tests: the converter writes them as JSON arrays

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
/// The verification of a field-pattern redaction on the copy for the other JSON node kinds a converter
/// can write under a matching key (array, object), a copy that is missing or is not an object, a key
/// spelled differently on the copy, and a message that carries no runtime key (#5861).
/// </summary>
public sealed class PIIRedactionVerificationNodeKindTests : IDisposable
{
    private const string SecretValue = "node-kind-sentinel-5861";

    public PIIRedactionVerificationNodeKindTests() => PIIPropertyScanner.ClearCache();

    public void Dispose() => PIIPropertyScanner.ClearCache();

    public static TheoryData<string> Flows => ["MaskObject", "MaskForLog", "MaskForAudit", "MaskForAuditObject"];

    public static TheoryData<string> GenericFlows => ["MaskObject", "MaskForLog", "MaskForAudit"];

    private static PIIMasker CreateSut() =>
        new(Options.Create(new PIIOptions()), Substitute.For<ILogger<PIIMasker>>(),
            new ServiceCollection().BuildServiceProvider());

    private static T RunFlow<T>(string flow, T value)
        where T : class
    {
        var sut = CreateSut();
        return flow switch
        {
            "MaskObject" => sut.MaskObject(value),
            "MaskForLog" => sut.MaskForLog(value),
            "MaskForAudit" => sut.MaskForAudit(value),
            _ => (T)sut.MaskForAudit((object)value),
        };
    }

    private static void AssertFailsClosedNamingOnlyTheType<T>(string flow, T value, string runtimeKey)
        where T : class
    {
        var ex = Should.Throw<InvalidOperationException>(() => RunFlow(flow, value));

        ex.Message.ShouldContain(value.GetType().Name);
        ex.Message.ShouldNotContain(runtimeKey);
        ex.Message.ShouldNotContain(SecretValue);
    }

    // ---- an array under a matching key (item: any non-empty node counts as redacted) ----

    [JsonConverter(typeof(ArrayConverter))]
    private sealed class ArrayDto
    {
        public string[] CreditCards => [SecretValue];
    }

    private sealed class ArrayConverter : JsonConverter<ArrayDto>
    {
        public override ArrayDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new ArrayDto();
        }

        public override void Write(Utf8JsonWriter writer, ArrayDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteStartArray("CreditCards");
            foreach (var card in value.CreditCards)
            {
                writer.WriteStringValue(card);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_ConverterTypeWritingAnArrayUnderAMatchingKey_FailsClosed(string flow)
    {
        AssertFailsClosedNamingOnlyTheType(flow, new ArrayDto(), "CreditCards");
    }

    // ---- an object under a matching key ----

    [JsonConverter(typeof(ObjectConverter))]
    private sealed class ObjectDto
    {
        public string Detail => SecretValue;
    }

    private sealed class ObjectConverter : JsonConverter<ObjectDto>
    {
        public override ObjectDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new ObjectDto();
        }

        public override void Write(Utf8JsonWriter writer, ObjectDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteStartObject("Secrets");
            writer.WriteString("Detail", value.Detail);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_ConverterTypeWritingAnObjectUnderAMatchingKey_FailsClosed(string flow)
    {
        AssertFailsClosedNamingOnlyTheType(flow, new ObjectDto(), "Secrets");
    }

    // ---- a copy that is null (write-only converter) must never fall back to the original ----

    [JsonConverter(typeof(WriteOnlyConverter))]
    private sealed class WriteOnlyDto
    {
        public int Id => 1;
    }

    private sealed class WriteOnlyConverter : JsonConverter<WriteOnlyDto>
    {
        public override WriteOnlyDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return null;
        }

        public override void Write(Utf8JsonWriter writer, WriteOnlyDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteNumber("id", value.Id);
            writer.WriteStartObject("credentials");
            writer.WriteString("password", SecretValue);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }
    }

    [JsonConverter(typeof(WriteOnlyNotedConverter))]
    private sealed class WriteOnlyNotedDto
    {
        [MaskInLogs]
        public string Note { get; set; } = "visible";
    }

    private sealed class WriteOnlyNotedConverter : JsonConverter<WriteOnlyNotedDto>
    {
        public override WriteOnlyNotedDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return null;
        }

        public override void Write(Utf8JsonWriter writer, WriteOnlyNotedDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteStartObject("credentials");
            writer.WriteString("password", SecretValue);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_NullCopyWithoutDecoratedMembers_FailsClosedInsteadOfReturningTheOriginal(string flow)
    {
        var original = new WriteOnlyDto();

        var ex = Should.Throw<InvalidOperationException>(() => RunFlow(flow, original));

        ex.Message.ShouldContain(nameof(WriteOnlyDto));
        ex.Message.ShouldNotContain(SecretValue);
    }

    [Theory]
    [InlineData("MaskObject")]
    [InlineData("MaskForAudit")]
    public void Flow_NullCopyWithAContextIgnoredDecoratedMember_FailsClosedInsteadOfReturningTheOriginal(string flow)
    {
        var ex = Should.Throw<InvalidOperationException>(() => RunFlow(flow, new WriteOnlyNotedDto()));

        ex.Message.ShouldContain(nameof(WriteOnlyNotedDto));
        ex.Message.ShouldNotContain(SecretValue);
    }

    // ---- the key spelled differently on the copy (masked as its base type) ----

    private class SpellingBaseDto
    {
        public string Password => SecretValue;
    }

    [JsonConverter(typeof(SpellingConverter))]
    private sealed class SpellingDerivedDto : SpellingBaseDto
    {
    }

    private sealed class SpellingConverter : JsonConverter<SpellingDerivedDto>
    {
        public override SpellingDerivedDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new SpellingDerivedDto();
        }

        public override void Write(Utf8JsonWriter writer, SpellingDerivedDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("Password", value.Password);
            writer.WriteEndObject();
        }
    }

    [Theory]
    [MemberData(nameof(GenericFlows))]
    public void Flow_KeySpelledDifferentlyOnTheBaseCopy_FailsClosed(string flow)
    {
        var ex = Should.Throw<InvalidOperationException>(() => RunFlow<SpellingBaseDto>(flow, new SpellingDerivedDto()));

        ex.Message.ShouldContain(nameof(SpellingDerivedDto));
        ex.Message.ShouldNotContain(SecretValue);
    }

    // ---- a copy that is not an object, is missing the key, or holds a JSON null ----

    [JsonConverter(typeof(ShapeShiftingConverter))]
    private sealed class ShapeShiftingDto
    {
        public bool FromCopy { get; init; }
    }

    private sealed class ShapeShiftingConverter : JsonConverter<ShapeShiftingDto>
    {
        public override ShapeShiftingDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new ShapeShiftingDto { FromCopy = true };
        }

        public override void Write(Utf8JsonWriter writer, ShapeShiftingDto value, JsonSerializerOptions options)
        {
            if (value.FromCopy)
            {
                writer.WriteStartArray();
                writer.WriteStringValue("not an object");
                writer.WriteEndArray();
                return;
            }

            writer.WriteStartObject();
            writer.WriteString("Password", SecretValue);
            writer.WriteEndObject();
        }
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_CopyThatIsNotAnObject_FailsClosed(string flow)
    {
        AssertFailsClosedNamingOnlyTheType(flow, new ShapeShiftingDto(), "Password");
    }

    [JsonConverter(typeof(OmittingConverter))]
    private sealed class OmittingDto
    {
        public bool FromCopy { get; init; }
    }

    private sealed class OmittingConverter : JsonConverter<OmittingDto>
    {
        public override OmittingDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new OmittingDto { FromCopy = true };
        }

        public override void Write(Utf8JsonWriter writer, OmittingDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("Name", "visible");
            if (!value.FromCopy)
            {
                writer.WriteString("Password", SecretValue);
            }

            writer.WriteEndObject();
        }
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_CopyThatDoesNotWriteTheKey_HoldsNothingAndDoesNotFail(string flow)
    {
        RunFlow(flow, new OmittingDto()).FromCopy.ShouldBeTrue();
    }

    [JsonConverter(typeof(NullWritingConverter))]
    private sealed class NullWritingDto
    {
        public bool FromCopy { get; init; }
    }

    private sealed class NullWritingConverter : JsonConverter<NullWritingDto>
    {
        public override NullWritingDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new NullWritingDto { FromCopy = true };
        }

        public override void Write(Utf8JsonWriter writer, NullWritingDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            if (value.FromCopy)
            {
                writer.WriteNull("Password");
            }
            else
            {
                writer.WriteString("Password", SecretValue);
            }

            writer.WriteEndObject();
        }
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_CopyThatWritesAJsonNull_HoldsNothingAndDoesNotFail(string flow)
    {
        RunFlow(flow, new NullWritingDto()).FromCopy.ShouldBeTrue();
    }

    // ---- a readonly field bound through a constructor parameter is written back ----

    private sealed class ConstructorBoundFieldDto
    {
        [JsonInclude]
        public readonly string Token;

        [JsonConstructor]
        public ConstructorBoundFieldDto(string token) => Token = token;
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_ReadonlyFieldBoundByAConstructorParameter_IsRedactedWithoutFailing(string flow)
    {
        RunFlow(flow, new ConstructorBoundFieldDto(SecretValue)).Token.ShouldBe("[REDACTED]");
    }
}
