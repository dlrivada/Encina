using System.Reflection;
using Encina.DomainModeling;
using LanguageExt;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for the result mapper extensions and their registration methods.
/// </summary>
public class ResultMapperGuardTests
{
    private static readonly IResultMapper<int, int> Mapper = new IdentityMapper();

    private static readonly IAsyncResultMapper<int, int> AsyncMapper = new IdentityMapper();

    private static readonly Assembly ScanTarget = typeof(ResultMapperGuardTests).Assembly;

    private sealed class IdentityMapper : IResultMapper<int, int>, IAsyncResultMapper<int, int>
    {
        public Either<MappingError, int> Map(int domain) => domain;

        public Task<Either<MappingError, int>> MapAsync(int domain, CancellationToken cancellationToken = default)
            => Task.FromResult(Map(domain));
    }

    [Fact]
    public void MappingErrorOperationFailed_NullException_Throws()
        => Should.Throw<ArgumentNullException>(() => MappingError.OperationFailed<int, int>(null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void RepositoryErrorOperationFailed_NullException_Throws()
        => Should.Throw<ArgumentNullException>(() => RepositoryError.OperationFailed<IdentityMapper>("Insert", null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void MapAll_NullMapper_Throws()
        => Should.Throw<ArgumentNullException>(() => ((IResultMapper<int, int>)null!).MapAll([1]))
            .ParamName.ShouldBe("mapper");

    [Fact]
    public void MapAll_NullDomains_Throws()
        => Should.Throw<ArgumentNullException>(() => Mapper.MapAll(null!))
            .ParamName.ShouldBe("domains");

    [Fact]
    public void MapAllCollectErrors_NullMapper_Throws()
        => Should.Throw<ArgumentNullException>(() => ((IResultMapper<int, int>)null!).MapAllCollectErrors([1]))
            .ParamName.ShouldBe("mapper");

    [Fact]
    public void MapAllCollectErrors_NullDomains_Throws()
        => Should.Throw<ArgumentNullException>(() => Mapper.MapAllCollectErrors(null!))
            .ParamName.ShouldBe("domains");

    [Fact]
    public async Task MapAllAsync_NullMapper_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() => ((IAsyncResultMapper<int, int>)null!).MapAllAsync([1])))
            .ParamName.ShouldBe("mapper");

    [Fact]
    public async Task MapAllAsync_NullDomains_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() => AsyncMapper.MapAllAsync(null!)))
            .ParamName.ShouldBe("domains");

    [Fact]
    public void Compose_NullFirst_Throws()
        => Should.Throw<ArgumentNullException>(() => ((IResultMapper<int, int>)null!).Compose(Mapper))
            .ParamName.ShouldBe("first");

    [Fact]
    public void Compose_NullSecond_Throws()
        => Should.Throw<ArgumentNullException>(() => Mapper.Compose((IResultMapper<int, int>)null!))
            .ParamName.ShouldBe("second");

    [Fact]
    public void TryMap_NullMapper_ReturnsNone()
        => ((IResultMapper<int, int>)null!).TryMap(1).IsNone.ShouldBeTrue();

    [Fact]
    public void TryMap_NullDomain_ReturnsNone()
    {
        var mapper = Substitute.For<IResultMapper<string, int>>();

        mapper.TryMap(null!).IsNone.ShouldBeTrue();

        mapper.DidNotReceive().Map(Arg.Any<string>());
    }

    [Fact]
    public void AddResultMapper_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ((IServiceCollection)null!).AddResultMapper<int, int, IdentityMapper>())
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddAsyncResultMapper_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ((IServiceCollection)null!).AddAsyncResultMapper<int, int, IdentityMapper>())
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddResultMappersFromAssembly_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ((IServiceCollection)null!).AddResultMappersFromAssembly(ScanTarget))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddResultMappersFromAssembly_NullAssembly_Throws()
        => Should.Throw<ArgumentNullException>(() => new ServiceCollection().AddResultMappersFromAssembly(null!))
            .ParamName.ShouldBe("assembly");
}
