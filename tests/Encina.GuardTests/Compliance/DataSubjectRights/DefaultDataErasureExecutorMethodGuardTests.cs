#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern
using Encina.Compliance.DataSubjectRights;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

namespace Encina.GuardTests.Compliance.DataSubjectRights;

/// <summary>
/// Deep method-level guard tests for <see cref="DefaultDataErasureExecutor"/>.
/// </summary>
public class DefaultDataErasureExecutorMethodGuardTests
{
    private readonly DefaultDataErasureExecutor _sut;

    public DefaultDataErasureExecutorMethodGuardTests()
    {
        _sut = new DefaultDataErasureExecutor(
            Substitute.For<IPersonalDataLocator>(),
            Substitute.For<IDataErasureStrategy>(),
            NullLogger<DefaultDataErasureExecutor>.Instance);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EraseAsync_NullOrWhitespaceSubjectId_ThrowsArgumentException(string? subjectId)
    {
        var act = () => _sut.EraseAsync(subjectId!, new ErasureScope { Reason = ErasureReason.NoLongerNecessary }).AsTask();
        await Should.ThrowAsync<ArgumentException>(act);
    }

    [Fact]
    public async Task EraseAsync_NullScope_ThrowsArgumentNullException()
    {
        var act = () => _sut.EraseAsync("subject-1", null!).AsTask();
        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("scope");
    }

    // A location of another subject, or with an undefined origin, is refused by value (#5405).
    [Theory]
    [InlineData("subject-b", PersonalDataOrigin.ApplicationStore)]
    [InlineData("", PersonalDataOrigin.ApplicationStore)]
    [InlineData("subject-1", (PersonalDataOrigin)0)]
    public async Task EraseAsync_LocationOfAnotherSubjectOrUndefinedOrigin_CountsAsFailed(
        string locationSubjectId, PersonalDataOrigin origin)
    {
        var locator = Substitute.For<IPersonalDataLocator>();
        IReadOnlyList<PersonalDataLocation> locations =
        [
            new PersonalDataLocation
            {
                EntityType = typeof(object),
                EntityId = "row-1",
                SubjectId = locationSubjectId,
                Origin = origin,
                FieldName = "Email",
                Category = PersonalDataCategory.Contact,
                IsErasable = true,
                IsPortable = false,
                HasLegalRetention = false
            }
        ];
        locator.LocateAllDataAsync("subject-1", Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(LanguageExt.Prelude.Right<EncinaError, IReadOnlyList<PersonalDataLocation>>(locations)));
        var strategy = Substitute.For<IDataErasureStrategy>();
        var sut = new DefaultDataErasureExecutor(locator, strategy, NullLogger<DefaultDataErasureExecutor>.Instance);

        var result = await sut.EraseAsync("subject-1", new ErasureScope { Reason = ErasureReason.NoLongerNecessary });

        result.IfRight(r => r.FieldsFailed.ShouldBe(1));
        result.IsRight.ShouldBeTrue();
        await strategy.DidNotReceive().EraseFieldAsync(Arg.Any<PersonalDataLocation>(), Arg.Any<CancellationToken>());
    }
}
