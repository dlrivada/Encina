using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for <see cref="FeatureSliceConfiguration"/>, <see cref="FeatureSliceExtensions"/>
/// and <see cref="UseCaseHandlerExtensions"/>.
/// </summary>
public class FeatureSliceGuardTests
{
    private sealed class TestSlice : FeatureSlice
    {
        public override string FeatureName => "Test";

        public override void ConfigureServices(IServiceCollection services)
        {
        }
    }

    private sealed class TestHandler : IUseCaseHandler<int>
    {
        public Task HandleAsync(int input, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private static readonly System.Reflection.Assembly Scan = typeof(FeatureSliceGuardTests).Assembly;

    [Fact]
    public void AddSlice_NullSlice_Throws()
        => Should.Throw<ArgumentNullException>(() => new FeatureSliceConfiguration().AddSlice(null!))
            .ParamName.ShouldBe("slice");

    [Fact]
    public void AddSlicesFromAssembly_NullAssembly_Throws()
        => Should.Throw<ArgumentNullException>(() => new FeatureSliceConfiguration().AddSlicesFromAssembly(null!))
            .ParamName.ShouldBe("assembly");

    [Fact]
    public void AddFeatureSlices_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() => FeatureSliceExtensions.AddFeatureSlices(null!, _ => { }))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddFeatureSlices_NullConfigure_Throws()
        => Should.Throw<ArgumentNullException>(() => new ServiceCollection().AddFeatureSlices(null!))
            .ParamName.ShouldBe("configure");

    [Fact]
    public void AddFeatureSlice_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() => FeatureSliceExtensions.AddFeatureSlice<TestSlice>(null!))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddFeatureSlicesFromAssembly_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() => FeatureSliceExtensions.AddFeatureSlicesFromAssembly(null!, Scan))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddFeatureSlicesFromAssembly_NullAssembly_Throws()
        => Should.Throw<ArgumentNullException>(() => new ServiceCollection().AddFeatureSlicesFromAssembly(null!))
            .ParamName.ShouldBe("assembly");

    [Fact]
    public void GetFeatureSlices_NullServiceProvider_Throws()
        => Should.Throw<ArgumentNullException>(() => FeatureSliceExtensions.GetFeatureSlices(null!))
            .ParamName.ShouldBe("serviceProvider");

    [Fact]
    public void GetFeatureSlice_NullServiceProvider_Throws()
        => Should.Throw<ArgumentNullException>(() => FeatureSliceExtensions.GetFeatureSlice(null!, "Orders"))
            .ParamName.ShouldBe("serviceProvider");

    [Fact]
    public void GetFeatureSlice_NullFeatureName_Throws()
        => Should.Throw<ArgumentNullException>(
                () => Substitute.For<IServiceProvider>().GetFeatureSlice(null!))
            .ParamName.ShouldBe("featureName");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GetFeatureSlice_BlankFeatureName_Throws(string featureName)
        => Should.Throw<ArgumentException>(
                () => Substitute.For<IServiceProvider>().GetFeatureSlice(featureName))
            .ParamName.ShouldBe("featureName");

    [Fact]
    public void AddUseCaseHandlersFromAssembly_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => UseCaseHandlerExtensions.AddUseCaseHandlersFromAssembly(null!, Scan))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddUseCaseHandlersFromAssembly_NullAssembly_Throws()
        => Should.Throw<ArgumentNullException>(
                () => new ServiceCollection().AddUseCaseHandlersFromAssembly(null!))
            .ParamName.ShouldBe("assembly");

    [Fact]
    public void AddUseCaseHandler_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => UseCaseHandlerExtensions.AddUseCaseHandler<TestHandler>(null!))
            .ParamName.ShouldBe("services");
}
