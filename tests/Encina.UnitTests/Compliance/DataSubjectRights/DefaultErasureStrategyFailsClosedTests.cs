using Encina.Compliance.DataSubjectRights;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using static LanguageExt.Prelude;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

namespace Encina.UnitTests.Compliance.DataSubjectRights;

/// <summary>
/// Regression test for #5216: with the default registration, an erasure that changes no data must
/// not be counted as erased.
/// </summary>
public class DefaultErasureStrategyFailsClosedTests
{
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
}
