using Encina.Compliance.DataSubjectRights;
using Encina.Marten.GDPR;
using Encina.Marten.GDPR.Abstractions;
using Encina.UnitTests.Marten.GDPR.Nested;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using Shouldly;

using static LanguageExt.Prelude;

#pragma warning disable CA2012 // NSubstitute configuration of ValueTask members

namespace Encina.UnitTests.Marten.GDPR;

public sealed class CryptoShredErasureStrategyTests
{
    private readonly ISubjectKeyProvider _mockKeyProvider = Substitute.For<ISubjectKeyProvider>();
    private readonly CryptoShredErasureStrategy _sut;

    public CryptoShredErasureStrategyTests()
    {
        _sut = new CryptoShredErasureStrategy(
            _mockKeyProvider,
            NullLogger<CryptoShredErasureStrategy>.Instance);
    }

    [Fact]
    public async Task EraseFieldAsync_DelegatesDeleteToKeyProvider()
    {
        // Arrange
        var location = new PersonalDataLocation
        {
            EntityType = typeof(TopLevelOwner),
            EntityId = "user-42",
            SubjectId = "user-42",
            Origin = PersonalDataOrigin.EventStore,
            FieldName = "Email",
            Category = PersonalDataCategory.Contact,
            IsErasable = true,
            IsPortable = false,
            HasLegalRetention = false
        };

        var shreddingResult = new CryptoShreddingResult
        {
            SubjectId = "user-42",
            KeysDeleted = 1,
            FieldsAffected = 0,
            ShreddedAtUtc = DateTimeOffset.UtcNow
        };

        _mockKeyProvider
            .DeleteSubjectKeysAsync("user-42", Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, CryptoShreddingResult>(shreddingResult));

        // Act
        var result = await _sut.EraseFieldAsync(location);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _mockKeyProvider.Received(1)
            .DeleteSubjectKeysAsync("user-42", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EraseFieldAsync_WhenKeyStoreFails_ReturnsError()
    {
        _mockKeyProvider
            .DeleteSubjectKeysAsync("user-42", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, CryptoShreddingResult>(CryptoShreddingErrors.KeyStoreError("DeleteKeys")));
        var location = new PersonalDataLocation
        {
            EntityType = typeof(TopLevelOwner),
            EntityId = "user-42",
            SubjectId = "user-42",
            Origin = PersonalDataOrigin.EventStore,
            FieldName = "Email",
            Category = PersonalDataCategory.Contact,
            IsErasable = true,
            IsPortable = false,
            HasLegalRetention = false
        };

        var result = await _sut.EraseFieldAsync(location);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe(CryptoShreddingErrors.KeyStoreErrorCode));
    }

    [Fact]
    public async Task EraseFieldAsync_SubjectAlreadyForgotten_SucceedsAndLogs8480()
    {
        var logger = new Microsoft.Extensions.Logging.Testing.FakeLogger<CryptoShredErasureStrategy>();
        var sut = new CryptoShredErasureStrategy(_mockKeyProvider, logger);
        // Arrange
        var location = new PersonalDataLocation
        {
            EntityType = typeof(TopLevelOwner),
            EntityId = "user-42",
            SubjectId = "user-42",
            Origin = PersonalDataOrigin.EventStore,
            FieldName = "Email",
            Category = PersonalDataCategory.Contact,
            IsErasable = true,
            IsPortable = false,
            HasLegalRetention = false
        };

        var error = CryptoShreddingErrors.SubjectForgotten("user-42");
        _mockKeyProvider
            .DeleteSubjectKeysAsync("user-42", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, CryptoShreddingResult>(error));

        // Act
        var result = await sut.EraseFieldAsync(location);

        // Assert
        result.IsRight.ShouldBeTrue();
        logger.Collector.GetSnapshot().ShouldContain(r => r.Id.Id == 8480);
        logger.Collector.GetSnapshot().ShouldAllBe(r => !r.Message.Contains("user-42"));
    }

    [Fact]
    public async Task EraseFieldAsync_SubjectHasNoKeys_ReturnsError()
    {
        // Arrange (#5404): the provider refuses to erase a subject that has no keys
        var error = EncinaErrors.Create("crypto.subject_has_no_keys", "No keys.");
        _mockKeyProvider
            .DeleteSubjectKeysAsync("user-42", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, CryptoShreddingResult>(error));

        // Act
        var result = await _sut.EraseFieldAsync(Location("user-42"));

        // Assert: the field is not counted as erased
        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("crypto.subject_has_no_keys"));
    }

    [Fact]
    public async Task EraseFieldAsync_InMemoryProviderWithoutKeys_FailsEveryTime()
    {
        // Arrange (#5404)
        var keys = new InMemorySubjectKeyProvider(TimeProvider.System, NullLogger<InMemorySubjectKeyProvider>.Instance);
        var sut = new CryptoShredErasureStrategy(keys, NullLogger<CryptoShredErasureStrategy>.Instance);

        // Act: a second location of the same id must not pass as "already forgotten"
        var first = await sut.EraseFieldAsync(Location("user-42"));
        var second = await sut.EraseFieldAsync(Location("user-42"));

        // Assert
        first.IsLeft.ShouldBeTrue();
        second.IsLeft.ShouldBeTrue();
    }

    private static PersonalDataLocation Location(string entityId) => new()
    {
        EntityType = typeof(TopLevelOwner),
        EntityId = entityId,
        SubjectId = entityId,
        Origin = PersonalDataOrigin.EventStore,
        FieldName = "Email",
        Category = PersonalDataCategory.Contact,
        IsErasable = true,
        IsPortable = false,
        HasLegalRetention = false
    };

    [Fact]
    public async Task EraseFieldAsync_DestroysTheKeysOfTheSubject_NotOfTheEntityId()
    {
        // Arrange
        var location = new PersonalDataLocation
        {
            EntityType = typeof(TopLevelOwner),
            EntityId = "row-7",
            SubjectId = "subject-abc-123",
            Origin = PersonalDataOrigin.EventStore,
            FieldName = "Name",
            Category = PersonalDataCategory.Other,
            IsErasable = true,
            IsPortable = false,
            HasLegalRetention = false
        };

        var shreddingResult = new CryptoShreddingResult
        {
            SubjectId = "subject-abc-123",
            KeysDeleted = 2,
            FieldsAffected = 0,
            ShreddedAtUtc = DateTimeOffset.UtcNow
        };

        _mockKeyProvider
            .DeleteSubjectKeysAsync("subject-abc-123", Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, CryptoShreddingResult>(shreddingResult));

        // Act
        var result = await _sut.EraseFieldAsync(location);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _mockKeyProvider.Received(1)
            .DeleteSubjectKeysAsync("subject-abc-123", Arg.Any<CancellationToken>());
        await _mockKeyProvider.DidNotReceive()
            .DeleteSubjectKeysAsync("row-7", Arg.Any<CancellationToken>());
    }

    // Only [CryptoShredded] fields are erased by destroying keys (#5405).
    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(NoPiiEvent))]
    public async Task EraseFieldAsync_EventStoreTypeWithNoCryptoShreddedField_ReturnsErrorAndKeepsTheKeys(Type entityType)
    {
        var result = await _sut.EraseFieldAsync(Location("user-42") with { EntityType = entityType });

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("dsr.location_not_crypto_shredded"));
        await _mockKeyProvider.DidNotReceive().DeleteSubjectKeysAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    // Only owners reachable through declared types count: an owner held behind an object member is refused.
    [Fact]
    public async Task EraseFieldAsync_OwnerBehindAnObjectMember_IsRefused()
    {
        var result = await _sut.EraseFieldAsync(Location("user-42") with { EntityType = typeof(EnvelopeEvent) });

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("dsr.location_not_crypto_shredded"));
        await _mockKeyProvider.DidNotReceive().DeleteSubjectKeysAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    private sealed class EnvelopeEvent
    {
        public object? Payload { get; set; }
    }

    [Fact]
    public async Task Executor_WithThisStrategy_CountsATypeWithNoCryptoShreddedFieldAsFailed()
    {
        var locator = Substitute.For<IPersonalDataLocator>();
        locator.LocateAllDataAsync("user-42", Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Right<EncinaError, IReadOnlyList<PersonalDataLocation>>(
                [Location("user-42") with { EntityType = typeof(NoPiiEvent) }])));
        var executor = new DefaultDataErasureExecutor(locator, _sut, NullLogger<DefaultDataErasureExecutor>.Instance);

        var result = await executor.EraseAsync("user-42", new ErasureScope { Reason = ErasureReason.ConsentWithdrawn });

        var erasure = result.Match(Right: r => r, Left: e => throw new InvalidOperationException(e.GetCode().IfNone("?")));
        erasure.FieldsErased.ShouldBe(0);
        erasure.FieldsFailed.ShouldBe(1);
        await _mockKeyProvider.DidNotReceive().DeleteSubjectKeysAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    // The strategy is public: calling it directly with a location of another store must not destroy keys (#5405).
    [Theory]
    [InlineData(PersonalDataOrigin.ApplicationStore)]
    [InlineData((PersonalDataOrigin)0)]
    [InlineData((PersonalDataOrigin)99)]
    public async Task EraseFieldAsync_OriginNotEventStore_ReturnsErrorAndKeepsTheKeys(PersonalDataOrigin origin)
    {
        var result = await _sut.EraseFieldAsync(Location("user-42") with { Origin = origin });

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("dsr.location_origin_not_event_store"));
        await _mockKeyProvider.DidNotReceive().DeleteSubjectKeysAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
