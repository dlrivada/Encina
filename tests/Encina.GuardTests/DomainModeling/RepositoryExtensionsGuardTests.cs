using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for <see cref="RepositoryExtensions"/>.
/// </summary>
public class RepositoryExtensionsGuardTests
{
    private static IReadOnlyRepository<IEntity<int>, int> ReadRepository()
        => Substitute.For<IReadOnlyRepository<IEntity<int>, int>>();

    private static IRepository<IEntity<int>, int> Repository()
        => Substitute.For<IRepository<IEntity<int>, int>>();

    [Fact]
    public async Task GetByIdOrErrorAsync_NullRepository_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => RepositoryExtensions.GetByIdOrErrorAsync<IEntity<int>, int>(null!, 1)))
            .ParamName.ShouldBe("repository");

    [Fact]
    public async Task GetByIdOrThrowAsync_NullRepository_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => RepositoryExtensions.GetByIdOrThrowAsync<IEntity<int>, int>(null!, 1)))
            .ParamName.ShouldBe("repository");

    [Fact]
    public async Task AddIfNotExistsAsync_NullRepository_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => RepositoryExtensions.AddIfNotExistsAsync<IEntity<int>, int>(null!, Substitute.For<IEntity<int>>())))
            .ParamName.ShouldBe("repository");

    [Fact]
    public async Task AddIfNotExistsAsync_NullEntity_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => Repository().AddIfNotExistsAsync<IEntity<int>, int>(null!)))
            .ParamName.ShouldBe("entity");

    [Fact]
    public async Task UpdateIfExistsAsync_NullRepository_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => RepositoryExtensions.UpdateIfExistsAsync<IEntity<int>, int>(null!, 1, _ => { })))
            .ParamName.ShouldBe("repository");

    [Fact]
    public async Task UpdateIfExistsAsync_NullUpdateAction_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => Repository().UpdateIfExistsAsync<IEntity<int>, int>(1, null!)))
            .ParamName.ShouldBe("updateAction");

    [Fact]
    public async Task FindOrEmptyAsync_NullRepository_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => RepositoryExtensions.FindOrEmptyAsync<IEntity<int>, int>(null!, null!)))
            .ParamName.ShouldBe("repository");

    [Fact]
    public async Task FindOrEmptyAsync_NullSpecification_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => ReadRepository().FindOrEmptyAsync<IEntity<int>, int>(null!)))
            .ParamName.ShouldBe("specification");
}
