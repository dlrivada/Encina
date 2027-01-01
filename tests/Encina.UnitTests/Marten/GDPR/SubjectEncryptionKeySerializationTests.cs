using System.Text.Json;

using Encina.Marten.GDPR;

namespace Encina.UnitTests.Marten.GDPR;

/// <summary>
/// <see cref="SubjectEncryptionKey"/> holds a live AES key: no serializer may write it (#3854).
/// </summary>
[Trait("Category", "Unit")]
public sealed class SubjectEncryptionKeySerializationTests
{
    private static SubjectEncryptionKey NewKey(byte fill = 0xAB) =>
        new() { Version = 3, KeyMaterial = Enumerable.Repeat(fill, 32).ToArray() };

    [Fact]
    public void Serialize_NeverWritesTheKeyMaterial()
    {
        var key = NewKey();

        var json = JsonSerializer.Serialize(key);

        json.ShouldNotContain(Convert.ToBase64String(key.KeyMaterial));
        json.ShouldNotContain("KeyMaterial", Case.Insensitive);
    }

    [Fact]
    public void Serialize_KeepsTheVersion()
    {
        var json = JsonSerializer.Serialize(NewKey());

        json.ShouldContain("\"Version\":3");
    }

    [Fact]
    public void Deserialize_IsRefused()
    {
        Should.Throw<NotSupportedException>(() => JsonSerializer.Deserialize<SubjectEncryptionKey>("{\"Version\":3}"));
    }

    [Fact]
    public void Serialize_Null_WritesNull()
    {
        JsonSerializer.Serialize<SubjectEncryptionKey?>(null).ShouldBe("null");
    }

    [Fact]
    public void ToString_OmitsTheKeyMaterial()
    {
        var key = NewKey();

        var text = key.ToString();

        text.ShouldContain("Version = 3");
        text.ShouldNotContain(Convert.ToBase64String(key.KeyMaterial));
        text.ShouldNotContain("KeyMaterial", Case.Insensitive);
    }
}
