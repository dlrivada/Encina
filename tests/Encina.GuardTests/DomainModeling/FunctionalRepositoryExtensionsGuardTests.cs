using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for <see cref="FunctionalRepositoryExtensions"/>.
/// </summary>
public class FunctionalRepositoryExtensionsGuardTests
{
    private static IFunctionalReadRepository<object, int> ReadRepository()
        => Substitute.For<IFunctionalReadRepository<object, int>>();

    private static IFunctionalRepository<object, int> Repository()
        => Substitute.For<IFunctionalRepository<object, int>>();

    [Fact]
    public async Task GetByIdAndMapAsync_NullRepository_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => FunctionalRepositoryExtensions.GetByIdAndMapAsync<object, int, string>(
                    null!,
                    1,
                    (Func<object, string>)(_ => "x"))))
            .ParamName.ShouldBe("repository");

    [Fact]
    public async Task GetByIdAndMapAsync_NullSelector_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => ReadRepository().GetByIdAndMapAsync<object, int, string>(1, (Func<object, string>)null!)))
            .ParamName.ShouldBe("selector");

    [Fact]
    public async Task GetByIdAndMapAsync_Async_NullRepository_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => FunctionalRepositoryExtensions.GetByIdAndMapAsync<object, int, string>(
                    null!,
                    1,
                    (Func<object, Task<string>>)(_ => Task.FromResult("x")))))
            .ParamName.ShouldBe("repository");

    [Fact]
    public async Task GetByIdAndMapAsync_Async_NullSelector_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => ReadRepository().GetByIdAndMapAsync<object, int, string>(1, (Func<object, Task<string>>)null!)))
            .ParamName.ShouldBe("selector");

    [Fact]
    public async Task GetAndUpdateAsync_NullRepository_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => FunctionalRepositoryExtensions.GetAndUpdateAsync<object, int>(null!, 1, _ => { })))
            .ParamName.ShouldBe("repository");

    [Fact]
    public async Task GetAndUpdateAsync_NullUpdateAction_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => Repository().GetAndUpdateAsync<object, int>(1, null!)))
            .ParamName.ShouldBe("updateAction");

    [Fact]
    public async Task AddIfNotExistsAsync_NullRepository_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => FunctionalRepositoryExtensions.AddIfNotExistsAsync<object, int>(
                    null!,
                    new object(),
                    null!)))
            .ParamName.ShouldBe("repository");

    [Fact]
    public async Task AddIfNotExistsAsync_NullEntity_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => Repository().AddIfNotExistsAsync<object, int>(null!, null!)))
            .ParamName.ShouldBe("entity");

    [Fact]
    public async Task AddIfNotExistsAsync_NullExistsSpecification_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => Repository().AddIfNotExistsAsync<object, int>(new object(), null!)))
            .ParamName.ShouldBe("existsSpecification");
}
