using Encina.DomainModeling;
using Encina.DomainModeling.Diagnostics;
using LanguageExt;

namespace Encina.GuardTests.Infrastructure.OpenTelemetry;

/// <summary>
/// Guard tests for <see cref="RepositoryInstrumentation"/>: a null inner or a null, empty or whitespace
/// provider name is rejected, and a valid call returns a wrapper that forwards to the inner instance.
/// </summary>
[Trait("Category", "Guard")]
public sealed class RepositoryInstrumentationGuardTests
{
    [Fact]
    public void WrapRepository_NullInner_ThrowsArgumentNullExceptionNamingInner()
    {
        var act = () => RepositoryInstrumentation.Wrap<TestEntity, Guid>(null!, "test-provider");

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("inner");
    }

    [Fact]
    public void WrapRepository_NullProvider_ThrowsArgumentNullExceptionNamingProvider()
    {
        var inner = Substitute.For<IFunctionalRepository<TestEntity, Guid>>();

        var act = () => RepositoryInstrumentation.Wrap(inner, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("provider");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void WrapRepository_EmptyOrWhitespaceProvider_ThrowsArgumentExceptionNamingProvider(string provider)
    {
        var inner = Substitute.For<IFunctionalRepository<TestEntity, Guid>>();

        var act = () => RepositoryInstrumentation.Wrap(inner, provider);

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("provider");
    }

    [Fact]
    public async Task WrapRepository_ValidArguments_ReturnsWrapperThatForwardsToInner()
    {
        var id = Guid.NewGuid();
        var entity = new TestEntity { Id = id };
        var inner = Substitute.For<IFunctionalRepository<TestEntity, Guid>>();
        inner.GetByIdAsync(id, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Prelude.Right<EncinaError, TestEntity>(entity)));

        var sut = RepositoryInstrumentation.Wrap(inner, "test-provider");
        var result = await sut.GetByIdAsync(id);

        sut.ShouldNotBeSameAs(inner);
        result.IsRight.ShouldBeTrue();
        result.IfRight(found => found.ShouldBeSameAs(entity));
        await inner.Received(1).GetByIdAsync(id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void WrapBulkOperations_NullInner_ThrowsArgumentNullExceptionNamingInner()
    {
        var act = () => RepositoryInstrumentation.Wrap<TestEntity>(null!, "test-provider");

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("inner");
    }

    [Fact]
    public void WrapBulkOperations_NullProvider_ThrowsArgumentNullExceptionNamingProvider()
    {
        var inner = Substitute.For<IBulkOperations<TestEntity>>();

        var act = () => RepositoryInstrumentation.Wrap(inner, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("provider");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void WrapBulkOperations_EmptyOrWhitespaceProvider_ThrowsArgumentExceptionNamingProvider(string provider)
    {
        var inner = Substitute.For<IBulkOperations<TestEntity>>();

        var act = () => RepositoryInstrumentation.Wrap(inner, provider);

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("provider");
    }

    [Fact]
    public async Task WrapBulkOperations_ValidArguments_ReturnsWrapperThatForwardsToInner()
    {
        var entities = new[] { new TestEntity() };
        var inner = Substitute.For<IBulkOperations<TestEntity>>();
        inner.BulkInsertAsync(entities, Arg.Any<BulkConfig?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Prelude.Right<EncinaError, int>(1)));

        var sut = RepositoryInstrumentation.Wrap(inner, "test-provider");
        var result = await sut.BulkInsertAsync(entities);

        sut.ShouldNotBeSameAs(inner);
        result.IsRight.ShouldBeTrue();
        await inner.Received(1).BulkInsertAsync(entities, Arg.Any<BulkConfig?>(), Arg.Any<CancellationToken>());
    }

    public sealed class TestEntity
    {
        public Guid Id { get; init; }
    }
}
