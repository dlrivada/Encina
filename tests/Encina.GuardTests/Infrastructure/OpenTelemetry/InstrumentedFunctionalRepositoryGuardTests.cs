using Encina.DomainModeling;
using Encina.OpenTelemetry.Repository;
using LanguageExt;

namespace Encina.GuardTests.Infrastructure.OpenTelemetry;

/// <summary>
/// Guard tests for the <c>InstrumentedFunctionalRepository</c> constructor. The constructor has no argument
/// checks, so the valid-argument path is run: the decorator forwards a call to the inner repository.
/// </summary>
[Trait("Category", "Guard")]
public sealed class InstrumentedFunctionalRepositoryGuardTests
{
    [Fact]
    public async Task GetByIdAsync_ValidInner_ForwardsToInnerRepositoryAndReturnsItsResult()
    {
        var id = Guid.NewGuid();
        var entity = new TestEntity { Id = id };
        var inner = Substitute.For<IFunctionalRepository<TestEntity, Guid>>();
        inner.GetByIdAsync(id, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Prelude.Right<EncinaError, TestEntity>(entity)));
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "test-provider");

        var result = await sut.GetByIdAsync(id);

        result.IsRight.ShouldBeTrue();
        result.IfRight(found => found.ShouldBeSameAs(entity));
        await inner.Received(1).GetByIdAsync(id, Arg.Any<CancellationToken>());
    }

    public sealed class TestEntity
    {
        public Guid Id { get; init; }
    }
}
