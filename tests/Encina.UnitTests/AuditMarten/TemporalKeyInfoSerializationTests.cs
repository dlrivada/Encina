using System.Text.Json;

using Encina.Audit.Marten.Crypto;

namespace Encina.UnitTests.AuditMarten;

/// <summary>
/// <see cref="TemporalKeyInfo"/> holds a live AES key: no serializer may write it (#3853).
/// </summary>
[Trait("Category", "Unit")]
public sealed class TemporalKeyInfoSerializationTests
{
    private static TemporalKeyInfo NewKey(byte fill = 0xAB) => new()
    {
        Period = "2026-03",
        KeyMaterial = Enumerable.Repeat(fill, 32).ToArray(),
        Version = 3,
        Status = TemporalKeyStatus.Active,
        CreatedAtUtc = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero)
    };

    [Fact]
    public void Serialize_NeverWritesTheKeyMaterial()
    {
        var key = NewKey();

        var json = JsonSerializer.Serialize(key);

        json.ShouldNotContain(Convert.ToBase64String(key.KeyMaterial));
        json.ShouldNotContain("KeyMaterial", Case.Insensitive);
    }

    [Fact]
    public void Serialize_KeepsTheLifecycleFields()
    {
        var json = JsonSerializer.Serialize(NewKey());

        json.ShouldContain("\"Period\":\"2026-03\"");
        json.ShouldContain("\"Version\":3");
        json.ShouldContain("\"Status\"");
        json.ShouldContain("\"CreatedAtUtc\"");
    }

    [Fact]
    public void Serialize_WritesTheDerivedKeyId_WithoutTheKeyMaterial()
    {
        var key = NewKey();

        var json = JsonSerializer.Serialize(key);

        key.KeyId.ShouldBe("temporal:2026-03:v3");
        json.ShouldContain("\"KeyId\":\"temporal:2026-03:v3\"");
        json.ShouldNotContain(Convert.ToBase64String(key.KeyMaterial));
        json.ShouldNotContain("KeyMaterial", Case.Insensitive);
    }

    [Fact]
    public void Deserialize_IsRefused()
    {
        Should.Throw<NotSupportedException>(() => JsonSerializer.Deserialize<TemporalKeyInfo>("{\"Version\":3}"));
    }

    [Fact]
    public void Serialize_Null_WritesNull()
    {
        JsonSerializer.Serialize<TemporalKeyInfo?>(null).ShouldBe("null");
    }

    [Fact]
    public void ToString_OmitsTheKeyMaterial()
    {
        var key = NewKey();

        var text = key.ToString();

        text.ShouldContain("Period = 2026-03");
        text.ShouldContain("Version = 3");
        text.ShouldNotContain(Convert.ToBase64String(key.KeyMaterial));
        text.ShouldContain("KeyMaterial = ***");
        text.ShouldNotContain("171");
    }

    [Fact]
    public void Serialize_DestroyedKey_WritesDestroyedAtWithoutKeyMaterial()
    {
        var key = NewKey() with
        {
            Status = TemporalKeyStatus.Destroyed,
            DestroyedAtUtc = new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero)
        };

        var json = JsonSerializer.Serialize(key);

        json.ShouldContain("\"DestroyedAtUtc\":\"2026-04-01T00:00:00+00:00\"");
        json.ShouldNotContain("KeyMaterial", Case.Insensitive);
        key.ToString().ShouldContain("DestroyedAtUtc = 2026-04-01");
    }
}
