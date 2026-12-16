using Encina.Compliance.DataSubjectRights;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using static LanguageExt.Prelude;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

namespace Encina.UnitTests.Compliance.DataSubjectRights;

/// <summary>
/// Unit tests for <see cref="HardDeleteErasureStrategy"/> verifying erasure behavior.
/// </summary>
public class HardDeleteErasureStrategyTests
{
    private readonly HardDeleteErasureStrategy _sut = new(
        NullLoggerFactory.Instance.CreateLogger<HardDeleteErasureStrategy>());

    /// <summary>
    /// Regression test for #5216: with the default registration, an erasure that changes no data
    /// must not be counted as erased.
    /// </summary>
    [Fact]
    public async Task EraseAsync_DefaultRegisteredStrategy_CountsTheFieldAsFailedNotErased()
    {
        var location = new PersonalDataLocation
        {
            EntityType = typeof(object),
            EntityId = "entity-1",
            FieldName = "Email",
            Category = PersonalDataCategory.Contact,
            IsErasable = true,
            IsPortable = true,
            HasLegalRetention = false,
            CurrentValue = "ana@example.org"
        };
        var locator = Substitute.For<IPersonalDataLocator>();
        locator.LocateAllDataAsync("subject-1", Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(
                Right<EncinaError, IReadOnlyList<PersonalDataLocation>>([location])));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(locator);
        services.AddEncinaDataSubjectRights();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var executor = scope.ServiceProvider.GetRequiredService<IDataErasureExecutor>();

        var result = await executor.EraseAsync(
            "subject-1", new ErasureScope { Reason = ErasureReason.ConsentWithdrawn });

        var erasure = result.Match(
            Right: r => r,
            Left: error => throw new InvalidOperationException(error.GetCode().IfNone("none")));
        erasure.FieldsErased.ShouldBe(0);
        erasure.FieldsFailed.ShouldBe(1);
    }

    [Theory]
    [InlineData("test@example.com")]
    [InlineData(null)]
    public async Task EraseFieldAsync_ValidLocation_FailsClosedWithoutPersonalData(string? currentValue)
    {
        var location = new PersonalDataLocation
        {
            EntityType = typeof(object),
            EntityId = "entity-1",
            FieldName = "Email",
            Category = PersonalDataCategory.Contact,
            IsErasable = true,
            IsPortable = true,
            HasLegalRetention = false,
            CurrentValue = currentValue
        };

        var result = await _sut.EraseFieldAsync(location);

        var error = result.Match(
            Right: _ => throw new InvalidOperationException("Expected a Left."),
            Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(DSRErrors.ErasureStrategyNotConfiguredCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        error.Message.ShouldContain("IDataErasureStrategy");
        error.Message.ShouldNotContain("entity-1");
        error.Message.ShouldNotContain("test@example.com");
    }
}
