using Encina.Compliance.DataSubjectRights;
using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;
using Encina.Marten.GDPR;

using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Encina.IntegrationTests.Infrastructure.Marten.GDPR;

/// <summary>
/// Integration tests for <see cref="PostgreSqlSubjectKeyProvider"/> using a real PostgreSQL instance.
/// </summary>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class PostgreSqlSubjectKeyProviderIntegrationTests : IAsyncLifetime
{
    private readonly MartenFixture _fixture;

    public PostgreSqlSubjectKeyProviderIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "Marten PostgreSQL container not available");
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetOrCreateSubjectKeyAsync_NewSubject_CreatesKey()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";

        // Act
        var result = await sut.GetOrCreateSubjectKeyAsync(subjectId);

        // Assert
        result.IsRight.ShouldBeTrue("Should create key for new subject");
        result.IfRight(key =>
        {
            key.KeyMaterial.Length.ShouldBe(32, "AES-256 key should be 32 bytes");
            key.Version.ShouldBe(1);
        });
    }

    [Fact]
    public async Task GetOrCreateSubjectKeyAsync_ExistingSubject_ReturnsSameKey()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";

        // Act
        var first = await sut.GetOrCreateSubjectKeyAsync(subjectId);
        var second = await sut.GetOrCreateSubjectKeyAsync(subjectId);

        // Assert
        first.IsRight.ShouldBeTrue();
        second.IsRight.ShouldBeTrue();

        byte[] firstKey = null!;
        byte[] secondKey = null!;
        first.IfRight(k => firstKey = k.KeyMaterial);
        second.IfRight(k => secondKey = k.KeyMaterial);

        firstKey.SequenceEqual(secondKey).ShouldBeTrue(
            "Getting the same subject twice should return the same key");
    }

    [Fact]
    public async Task GetSubjectKeyAsync_ExistingSubject_ReturnsKey()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";

        var createResult = await sut.GetOrCreateSubjectKeyAsync(subjectId);
        createResult.IsRight.ShouldBeTrue();

        // Act
        var getResult = await sut.GetSubjectKeyAsync(subjectId);

        // Assert
        getResult.IsRight.ShouldBeTrue("Should retrieve existing key");

        byte[] createdKey = null!;
        byte[] gottenKey = null!;
        createResult.IfRight(k => createdKey = k.KeyMaterial);
        getResult.IfRight(k => gottenKey = k);

        createdKey.SequenceEqual(gottenKey).ShouldBeTrue();
    }

    [Fact]
    public async Task GetSubjectKeyAsync_NonExistentSubject_ReturnsError()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);

        // Act
        var result = await sut.GetSubjectKeyAsync($"nonexistent-{Guid.NewGuid():N}");

        // Assert
        result.IsLeft.ShouldBeTrue("Should return error for non-existent subject");
    }

    [Fact]
    public async Task DeleteSubjectKeysAsync_ForgetsSubject()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";

        await sut.GetOrCreateSubjectKeyAsync(subjectId);

        // Act
        var deleteResult = await sut.DeleteSubjectKeysAsync(subjectId);

        // Assert
        deleteResult.IsRight.ShouldBeTrue("Delete should succeed");
        deleteResult.IfRight(r =>
        {
            r.SubjectId.ShouldBe(subjectId);
            r.KeysDeleted.ShouldBeGreaterThanOrEqualTo(1);
        });

        var forgottenResult = await sut.IsSubjectForgottenAsync(subjectId);
        forgottenResult.IsRight.ShouldBeTrue();
        forgottenResult.IfRight(f => f.ShouldBeTrue("Subject should be forgotten after delete"));
    }

    [Fact]
    public async Task DeleteSubjectKeysAsync_ForgottenSubject_GetKeyReturnsError()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";

        await sut.GetOrCreateSubjectKeyAsync(subjectId);
        await sut.DeleteSubjectKeysAsync(subjectId);

        // Act
        var getResult = await sut.GetSubjectKeyAsync(subjectId);

        // Assert
        getResult.IsLeft.ShouldBeTrue("Get key for forgotten subject should return error");
    }

    [Fact]
    public async Task DeleteSubjectKeysAsync_SubjectWithoutKeys_ReturnsErrorAndStoresNoMarker()
    {
        // Arrange (#5404)
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";

        // Act
        var result = await sut.DeleteSubjectKeysAsync(subjectId);

        // Assert
        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("crypto.subject_has_no_keys"));
        await using var query = _fixture.Store!.QuerySession();
        (await query.LoadAsync<SubjectForgottenMarker>($"forgotten:{subjectId}")).ShouldBeNull();
        (await sut.GetOrCreateSubjectKeyAsync(subjectId)).IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task ErasureStrategy_TypeWithNoCryptoShreddedProperty_KeepsTheKeys()
    {
        await using var session = _fixture.Store!.LightweightSession();
        var keys = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var sut = new CryptoShredErasureStrategy(keys, NullLogger<CryptoShredErasureStrategy>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";
        (await keys.GetOrCreateSubjectKeyAsync(subjectId)).IsRight.ShouldBeTrue();

        var result = await sut.EraseFieldAsync(new PersonalDataLocation
        {
            EntityType = typeof(string),
            EntityId = subjectId,
            SubjectId = subjectId,
            Origin = PersonalDataOrigin.EventStore,
            FieldName = "Email",
            Category = PersonalDataCategory.Contact,
            IsErasable = true,
            IsPortable = false,
            HasLegalRetention = false
        });

        result.IsLeft.ShouldBeTrue();
        ((bool)await keys.IsSubjectForgottenAsync(subjectId)).ShouldBeFalse();
    }

    [Fact]
    public async Task ErasureStrategy_SubjectWithKeys_SucceedsOnTheFirstAndTheRepeatedErasure()
    {
        // Arrange (#5404)
        await using var session = _fixture.Store!.LightweightSession();
        var keys = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var sut = new CryptoShredErasureStrategy(keys, NullLogger<CryptoShredErasureStrategy>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";
        (await keys.GetOrCreateSubjectKeyAsync(subjectId)).IsRight.ShouldBeTrue();
        var location = new PersonalDataLocation
        {
            EntityType = typeof(CryptoShreddingNestedIntegrationTests.ContactBlock),
            EntityId = subjectId,
            SubjectId = subjectId,
            Origin = PersonalDataOrigin.EventStore,
            FieldName = "Email",
            Category = PersonalDataCategory.Contact,
            IsErasable = true,
            IsPortable = false,
            HasLegalRetention = false
        };

        // Act
        var first = await sut.EraseFieldAsync(location);
        var repeated = await sut.EraseFieldAsync(location);

        // Assert
        first.IsRight.ShouldBeTrue();
        repeated.IsRight.ShouldBeTrue();
        ((bool)await keys.IsSubjectForgottenAsync(subjectId)).ShouldBeTrue();
    }

    [Fact]
    public async Task RotateSubjectKeyAsync_ProducesNewVersion()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";

        var originalResult = await sut.GetOrCreateSubjectKeyAsync(subjectId);
        originalResult.IsRight.ShouldBeTrue();

        byte[] originalKey = null!;
        originalResult.IfRight(k => originalKey = k.KeyMaterial);

        // Act
        var rotateResult = await sut.RotateSubjectKeyAsync(subjectId);

        // Assert
        rotateResult.IsRight.ShouldBeTrue("Rotation should succeed");
        rotateResult.IfRight(r =>
        {
            r.SubjectId.ShouldBe(subjectId);
            r.NewVersion.ShouldBe(2);
        });

        var newKeyResult = await sut.GetSubjectKeyAsync(subjectId);
        newKeyResult.IsRight.ShouldBeTrue();

        byte[] newKey = null!;
        newKeyResult.IfRight(k => newKey = k);

        originalKey.SequenceEqual(newKey).ShouldBeFalse("Rotated key should differ from original");
    }

    [Fact]
    public async Task GetOrCreateSubjectKeyAsync_AfterRotation_ReturnsTheActiveKeyWithItsVersion()
    {
        // Arrange (#1646): key material and version come from the same document
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";
        await sut.GetOrCreateSubjectKeyAsync(subjectId);
        (await sut.RotateSubjectKeyAsync(subjectId)).IsRight.ShouldBeTrue();
        var v2 = (byte[])await sut.GetSubjectKeyAsync(subjectId, version: 2);

        // Act
        var result = await sut.GetOrCreateSubjectKeyAsync(subjectId);

        // Assert
        var key = (SubjectEncryptionKey)result;
        key.Version.ShouldBe(2);
        key.KeyMaterial.SequenceEqual(v2).ShouldBeTrue();
    }

    [Fact]
    public async Task GetSubjectInfoAsync_ActiveSubject_ReturnsCorrectInfo()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";

        await sut.GetOrCreateSubjectKeyAsync(subjectId);

        // Act
        var infoResult = await sut.GetSubjectInfoAsync(subjectId);

        // Assert
        infoResult.IsRight.ShouldBeTrue();
        infoResult.IfRight(info =>
        {
            info.SubjectId.ShouldBe(subjectId);
            Assert.Equal(SubjectStatus.Active, info.Status);
            info.ActiveKeyVersion.ShouldBe(1);
            info.TotalKeyVersions.ShouldBe(1);
        });
    }

    [Fact]
    public async Task GetSubjectInfoAsync_ForgottenSubject_ReturnsCorrectInfo()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new PostgreSqlSubjectKeyProvider(
            session, TimeProvider.System, NullLogger<PostgreSqlSubjectKeyProvider>.Instance);
        var subjectId = $"integration-test-{Guid.NewGuid():N}";

        await sut.GetOrCreateSubjectKeyAsync(subjectId);
        await sut.DeleteSubjectKeysAsync(subjectId);

        // Act
        var infoResult = await sut.GetSubjectInfoAsync(subjectId);

        // Assert
        infoResult.IsRight.ShouldBeTrue();
        infoResult.IfRight(info =>
        {
            info.SubjectId.ShouldBe(subjectId);
            Assert.Equal(SubjectStatus.Forgotten, info.Status);
            info.ForgottenAtUtc.ShouldNotBeNull();
        });
    }
}
