#pragma warning disable CA1051 // Public fields are the subject of these tests: the serializer includes them with [JsonInclude]
#pragma warning disable CA1822 // Get-only DTO members must stay instance members: the serializer only sees instance properties

using System.Text.Json;
using System.Text.Json.Serialization;
using Encina.Security.PII;
using Encina.Security.PII.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Encina.UnitTests.Security.PII;

/// <summary>
/// A member redacted by a sensitive field pattern is verified on the copy when the serializer does not
/// write the type through the object contract (a type with its own <c>JsonConverter</c>) and when the
/// member is a public <c>readonly</c> field included with <c>[JsonInclude]</c>: masking fails closed
/// naming the type and the member, never a value (#5861).
/// </summary>
public sealed class PIIRedactionVerificationTests : IDisposable
{
    private const string SecretValue = "verify-sentinel-5861";
    private const int SecretNumber = 582861;

    public PIIRedactionVerificationTests() => PIIPropertyScanner.ClearCache();

    public void Dispose() => PIIPropertyScanner.ClearCache();

    [JsonConverter(typeof(RecomputingConverter))]
    private sealed class ConverterStringDto
    {
        public string Password => SecretValue;
    }

    private sealed class RecomputingConverter : JsonConverter<ConverterStringDto>
    {
        public override ConverterStringDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new ConverterStringDto();
        }

        public override void Write(Utf8JsonWriter writer, ConverterStringDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("Password", value.Password);
            writer.WriteEndObject();
        }
    }

    [JsonConverter(typeof(NumberConverter))]
    private sealed class ConverterNumberDto
    {
        public int SecretCode => SecretNumber;
    }

    private sealed class NumberConverter : JsonConverter<ConverterNumberDto>
    {
        public override ConverterNumberDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new ConverterNumberDto();
        }

        public override void Write(Utf8JsonWriter writer, ConverterNumberDto value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteNumber("SecretCode", value.SecretCode);
            writer.WriteEndObject();
        }
    }

    [JsonConverter(typeof(HonoringConverter))]
    private sealed class ConverterHonoringDto
    {
        public string Password { get; set; } = SecretValue;
    }

    private sealed class HonoringConverter : JsonConverter<ConverterHonoringDto>
    {
        public override ConverterHonoringDto? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            return new ConverterHonoringDto { Password = document.RootElement.GetProperty("Password").GetString()! };
        }

        public override void Write(Utf8JsonWriter writer, ConverterHonoringDto value, JsonSerializerOptions options)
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

    private sealed class ReadonlyFieldPairDto
    {
        [JsonInclude]
        public readonly string Name = "visible";

        [JsonInclude]
        public readonly string Secret = SecretValue;
    }

    private sealed class SettableFieldDto
    {
        [JsonInclude]
        public string Token = SecretValue;
    }

    public static TheoryData<string> Flows => ["MaskObject", "MaskForLog", "MaskForAudit", "MaskForAuditObject"];

    private static object RunFlow(string flow, object value)
    {
        var sut = CreateSut();
        return flow switch
        {
            "MaskObject" => RunMaskObject(sut, value),
            "MaskForLog" => RunMaskForLog(sut, value),
            "MaskForAudit" => RunMaskForAudit(sut, value),
            _ => sut.MaskForAudit(value),
        };
    }

    private static object RunMaskObject(PIIMasker sut, object value) => value switch
    {
        ConverterStringDto v => sut.MaskObject(v),
        ConverterNumberDto v => sut.MaskObject(v),
        ConverterHonoringDto v => sut.MaskObject(v),
        ReadonlyFieldDto v => sut.MaskObject(v),
        ReadonlyFieldPairDto v => sut.MaskObject(v),
        SettableFieldDto v => sut.MaskObject(v),
        _ => throw new NotSupportedException(),
    };

    private static object RunMaskForLog(PIIMasker sut, object value) => value switch
    {
        ConverterStringDto v => sut.MaskForLog(v),
        ConverterNumberDto v => sut.MaskForLog(v),
        ConverterHonoringDto v => sut.MaskForLog(v),
        ReadonlyFieldDto v => sut.MaskForLog(v),
        ReadonlyFieldPairDto v => sut.MaskForLog(v),
        SettableFieldDto v => sut.MaskForLog(v),
        _ => throw new NotSupportedException(),
    };

    private static object RunMaskForAudit(PIIMasker sut, object value) => value switch
    {
        ConverterStringDto v => sut.MaskForAudit(v),
        ConverterNumberDto v => sut.MaskForAudit(v),
        ConverterHonoringDto v => sut.MaskForAudit(v),
        ReadonlyFieldDto v => sut.MaskForAudit(v),
        ReadonlyFieldPairDto v => sut.MaskForAudit(v),
        SettableFieldDto v => sut.MaskForAudit(v),
        _ => throw new NotSupportedException(),
    };

    private static PIIMasker CreateSut() =>
        new(Options.Create(new PIIOptions()), Substitute.For<ILogger<PIIMasker>>(),
            new ServiceCollection().BuildServiceProvider());

    private static void AssertFailsClosed(Func<object> act, Type type, string memberName)
    {
        var ex = Should.Throw<InvalidOperationException>(act);

        ex.Message.ShouldContain(type.Name);
        ex.Message.ShouldContain(memberName);
        ex.Message.ShouldNotContain(SecretValue);
        ex.Message.ShouldNotContain(SecretNumber.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    // The key of a converter or dictionary can be runtime data: the message names the type only.
    private static void AssertFailsClosedWithoutTheKey(Func<object> act, Type type, string key)
    {
        var ex = Should.Throw<InvalidOperationException>(act);

        ex.Message.ShouldContain(type.Name);
        ex.Message.ShouldNotContain(key);
        ex.Message.ShouldNotContain(SecretValue);
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_ConverterTypeWithGetOnlyStringMemberMatchingAPattern_FailsClosed(string flow)
    {
        AssertFailsClosedWithoutTheKey(() => RunFlow(flow, new ConverterStringDto()), typeof(ConverterStringDto), "Password");
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_ConverterTypeWithNonStringMemberMatchingAPattern_FailsClosed(string flow)
    {
        AssertFailsClosedWithoutTheKey(() => RunFlow(flow, new ConverterNumberDto()), typeof(ConverterNumberDto), "SecretCode");
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_ConverterTypeThatHonorsTheRedactedValue_IsRedactedWithoutFailing(string flow)
    {
        var copy = (ConverterHonoringDto)RunFlow(flow, new ConverterHonoringDto());

        copy.Password.ShouldBe("[REDACTED]");
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_ReadonlyJsonIncludeFieldMatchingAPattern_FailsClosed(string flow)
    {
        AssertFailsClosed(() => RunFlow(flow, new ReadonlyFieldDto()), typeof(ReadonlyFieldDto), "Token");
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_ReadonlyFieldNextToAHarmlessOne_FailsClosedNamingOnlyTheRedactedMember(string flow)
    {
        var ex = Should.Throw<InvalidOperationException>(() => RunFlow(flow, new ReadonlyFieldPairDto()));

        ex.Message.ShouldContain("Secret");
        ex.Message.ShouldNotContain("Name");
    }

    [Theory]
    [MemberData(nameof(Flows))]
    public void Flow_SettableJsonIncludeFieldMatchingAPattern_IsRedactedWithoutFailing(string flow)
    {
        var copy = (SettableFieldDto)RunFlow(flow, new SettableFieldDto());

        copy.Token.ShouldBe("[REDACTED]");
    }

    private sealed class ExtensionDataDto
    {
        public string Name { get; set; } = "visible";

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? Extra { get; set; }
    }

    [Fact]
    public void MaskObject_ExtensionDataKeyMatchingAPattern_IsRedactedWithoutFailing()
    {
        var source = JsonSerializer.Deserialize<ExtensionDataDto>($$"""{"Name":"visible","ApiKey":"{{SecretValue}}"}""")!;

        var copy = CreateSut().MaskObject(source);

        copy.Extra!["ApiKey"].GetString().ShouldBe("[REDACTED]");
    }

    [Fact]
    public void MaskObject_DictionaryWithAKeyMatchingAPattern_IsRedactedWithoutFailing()
    {
        var copy = CreateSut().MaskObject(new Dictionary<string, string> { ["Password"] = SecretValue, ["Name"] = "visible" });

        copy["Password"].ShouldBe("[REDACTED]");
        copy["Name"].ShouldBe("visible");
    }

    [Fact]
    public void MaskObject_ConverterTypeWhoseSensitiveValueIsEmpty_IsRedactedWithoutFailing()
    {
        var copy = CreateSut().MaskObject(new ConverterHonoringDto { Password = string.Empty });

        copy.Password.ShouldBe("[REDACTED]");
    }
}
