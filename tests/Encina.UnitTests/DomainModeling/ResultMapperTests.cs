using System.Reflection;
using Encina.DomainModeling;
using Encina.Testing.Shouldly;

namespace Encina.UnitTests.DomainModeling;

/// <summary>
/// Unit tests for the result mapper extensions, their registration and <see cref="MappingError"/>.
/// </summary>
public class ResultMapperTests
{
    /// <summary>Maps non-negative numbers to text; negative numbers are the Left path.</summary>
    private sealed class TextMapper : IResultMapper<int, string>, IAsyncResultMapper<int, string>
    {
        public List<int> Seen { get; } = [];

        public Either<MappingError, string> Map(int domain)
        {
            Seen.Add(domain);

            return domain < 0
                ? MappingError.ValidationFailed<int, string>($"negative {domain}")
                : $"#{domain}";
        }

        public Task<Either<MappingError, string>> MapAsync(int domain, CancellationToken cancellationToken = default)
            => Task.FromResult(Map(domain));
    }

    private sealed class LengthMapper : IResultMapper<string, int>
    {
        public Either<MappingError, int> Map(string domain) => domain.Length;
    }

    private sealed class NegatedLengthMapper : IResultMapper<string, int>
    {
        public Either<MappingError, int> Map(string domain) => -domain.Length;
    }

    private abstract class AbstractMapper : IResultMapper<long, long>
    {
        public Either<MappingError, long> Map(long domain) => domain;
    }

    private sealed class ScannedAssembly(Func<Type[]> types) : Assembly
    {
        public override Type[] GetTypes() => types();
    }

    [Fact]
    public void MapAll_EveryItemMaps_ReturnsTheDtosInOrder()
        => new TextMapper().MapAll([1, 2]).ShouldBeRight().ShouldBe(["#1", "#2"]);

    [Fact]
    public void MapAll_AFailingItem_ReturnsItsErrorAndStops()
    {
        var mapper = new TextMapper();

        var error = mapper.MapAll([1, -2, 3]).ShouldBeLeft();

        error.Message.ShouldBe("Mapping validation failed: negative -2");
        mapper.Seen.ShouldBe([1, -2]);
    }

    [Fact]
    public void MapAllCollectErrors_EveryItemMaps_ReturnsTheDtos()
        => new TextMapper().MapAllCollectErrors([1, 2]).ShouldBeRight().ShouldBe(["#1", "#2"]);

    [Fact]
    public void MapAllCollectErrors_SeveralFailingItems_ReturnsEveryError()
    {
        var errors = new TextMapper().MapAllCollectErrors([-1, 2, -3]).ShouldBeLeft();

        errors.Select(e => e.Message).ShouldBe(
            ["Mapping validation failed: negative -1", "Mapping validation failed: negative -3"]);
    }

    [Fact]
    public async Task MapAllAsync_EveryItemMaps_ReturnsTheDtos()
        => (await new TextMapper().MapAllAsync([1, 2])).ShouldBeRight().ShouldBe(["#1", "#2"]);

    [Fact]
    public async Task MapAllAsync_AFailingItem_ReturnsItsErrorAndStops()
    {
        var mapper = new TextMapper();

        var error = (await mapper.MapAllAsync([-1, 2])).ShouldBeLeft();

        error.ErrorCode.ShouldBe("MAPPING_VALIDATION_FAILED");
        mapper.Seen.ShouldBe([-1]);
    }

    [Fact]
    public void Compose_BothSucceed_ChainsTheMappings()
        => new TextMapper().Compose(new LengthMapper()).Map(100).ShouldBeRight().ShouldBe(4);

    [Fact]
    public void Compose_FirstFails_ReturnsTheFirstError()
        => new TextMapper().Compose(new LengthMapper()).Map(-1).ShouldBeLeft()
            .Message.ShouldBe("Mapping validation failed: negative -1");

    [Fact]
    public void Compose_SecondFails_ReturnsTheSecondError()
        => new NegatedLengthMapper().Compose(new TextMapper()).Map("ab").ShouldBeLeft()
            .Message.ShouldBe("Mapping validation failed: negative -2");

    [Fact]
    public void MappingErrorFactories_DescribeEachFailure()
    {
        var cause = new FormatException("boom");

        var nullProperty = MappingError.NullProperty<int, string>("Name");
        var conversion = MappingError.ConversionFailed<int, string>("Age", cause);
        var empty = MappingError.EmptyCollection<int, string>("Items");
        var operation = MappingError.OperationFailed<int, string>(cause);

        nullProperty.ErrorCode.ShouldBe("MAPPING_NULL_PROPERTY");
        nullProperty.PropertyName.ShouldBe("Name");
        nullProperty.SourceType.ShouldBe(typeof(int));
        nullProperty.TargetType.ShouldBe(typeof(string));
        conversion.ErrorCode.ShouldBe("MAPPING_CONVERSION_FAILED");
        conversion.InnerException.ShouldBeSameAs(cause);
        empty.ErrorCode.ShouldBe("MAPPING_EMPTY_COLLECTION");
        empty.PropertyName.ShouldBe("Items");
        operation.ErrorCode.ShouldBe("MAPPING_OPERATION_FAILED");
        operation.Message.ShouldBe("Mapping operation failed: boom");
        operation.InnerException.ShouldBeSameAs(cause);
    }

    [Fact]
    public void AddResultMapper_RegistersTheMapperAsScopedByDefault()
    {
        var services = new ServiceCollection().AddResultMapper<int, string, TextMapper>();

        var descriptor = services.ShouldHaveSingleItem();
        descriptor.ServiceType.ShouldBe(typeof(IResultMapper<int, string>));
        descriptor.ImplementationType.ShouldBe(typeof(TextMapper));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddAsyncResultMapper_RegistersTheMapperWithTheRequestedLifetime()
    {
        var services = new ServiceCollection()
            .AddAsyncResultMapper<int, string, TextMapper>(ServiceLifetime.Singleton);

        var descriptor = services.ShouldHaveSingleItem();
        descriptor.ServiceType.ShouldBe(typeof(IAsyncResultMapper<int, string>));
        descriptor.ImplementationType.ShouldBe(typeof(TextMapper));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddResultMappersFromAssembly_RegistersEveryConcreteMapperInterface()
    {
        var assembly = new ScannedAssembly(
            () => [typeof(TextMapper), typeof(LengthMapper), typeof(AbstractMapper), typeof(string)]);

        var services = new ServiceCollection().AddResultMappersFromAssembly(assembly, ServiceLifetime.Transient);

        services.Select(d => (d.ServiceType, d.ImplementationType)).ShouldBe(
            [
                (typeof(IResultMapper<int, string>), typeof(TextMapper)),
                (typeof(IAsyncResultMapper<int, string>), typeof(TextMapper)),
                (typeof(IResultMapper<string, int>), typeof(LengthMapper))
            ],
            ignoreOrder: true);
        services.ShouldAllBe(d => d.Lifetime == ServiceLifetime.Transient);
    }

    [Fact]
    public void AddResultMappersFromAssembly_SomeTypesCannotLoad_RegistersTheLoadableOnes()
    {
        var assembly = new ScannedAssembly(
            () => throw new ReflectionTypeLoadException([typeof(LengthMapper), null], [new TypeLoadException()]));

        var services = new ServiceCollection().AddResultMappersFromAssembly(assembly);

        services.ShouldHaveSingleItem().ImplementationType.ShouldBe(typeof(LengthMapper));
    }
}
