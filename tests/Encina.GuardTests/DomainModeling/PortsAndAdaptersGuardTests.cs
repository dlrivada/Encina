using System.Reflection;
using Encina.DomainModeling;
using LanguageExt;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for <see cref="AdapterBase{TPort}"/> and the port registration extensions.
/// </summary>
public class PortsAndAdaptersGuardTests
{
    private static readonly Assembly ScanTarget = typeof(PortsAndAdaptersGuardTests).Assembly;

    private interface ITestPort : IOutboundPort;

    private sealed class TestPortAdapter : ITestPort;

    private sealed class ExposedAdapter(ILogger logger) : AdapterBase<ITestPort>(logger)
    {
        public Either<AdapterError, int> Run(string operationName, Func<int> operation)
            => Execute(operationName, operation);

        public Task<Either<AdapterError, int>> RunAsync(string operationName, Func<Task<int>> operation)
            => ExecuteAsync(operationName, operation);
    }

    private static ExposedAdapter CreateAdapter() => new(NullLogger.Instance);

    [Fact]
    public void AdapterErrorOperationFailed_NullException_Throws()
        => Should.Throw<ArgumentNullException>(() => AdapterError.OperationFailed<ITestPort>("op", null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void AdapterBase_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() => new ExposedAdapter(null!))
            .ParamName.ShouldBe("logger");

    [Fact]
    public void Execute_NullOperationName_Throws()
        => Should.Throw<ArgumentNullException>(() => CreateAdapter().Run(null!, () => 1))
            .ParamName.ShouldBe("operationName");

    [Fact]
    public void Execute_NullOperation_Throws()
        => Should.Throw<ArgumentNullException>(() => CreateAdapter().Run("op", null!))
            .ParamName.ShouldBe("operation");

    [Fact]
    public async Task ExecuteAsync_NullOperationName_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => CreateAdapter().RunAsync(null!, () => Task.FromResult(1))))
            .ParamName.ShouldBe("operationName");

    [Fact]
    public async Task ExecuteAsync_NullOperation_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() => CreateAdapter().RunAsync("op", null!)))
            .ParamName.ShouldBe("operation");

    [Fact]
    public void AddPort_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ((IServiceCollection)null!).AddPort<ITestPort, TestPortAdapter>())
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddPortFactory_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => ((IServiceCollection)null!).AddPort<ITestPort>(_ => new TestPortAdapter()))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddPortFactory_NullFactory_Throws()
        => Should.Throw<ArgumentNullException>(
                () => new ServiceCollection().AddPort((Func<IServiceProvider, ITestPort>)null!))
            .ParamName.ShouldBe("factory");

    [Fact]
    public void AddPortsFromAssembly_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() => ((IServiceCollection)null!).AddPortsFromAssembly(ScanTarget))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddPortsFromAssembly_NullAssembly_Throws()
        => Should.Throw<ArgumentNullException>(() => new ServiceCollection().AddPortsFromAssembly(null!))
            .ParamName.ShouldBe("assembly");

    [Fact]
    public void AddPortsFromAssemblies_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() => ((IServiceCollection)null!).AddPortsFromAssemblies([]))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddPortsFromAssemblies_NullAssemblies_Throws()
        => Should.Throw<ArgumentNullException>(() => new ServiceCollection().AddPortsFromAssemblies(null!))
            .ParamName.ShouldBe("assemblies");
}
