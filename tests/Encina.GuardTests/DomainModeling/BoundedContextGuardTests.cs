using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for the bounded context attribute, <see cref="ContextMap"/>,
/// <see cref="BoundedContextValidator"/> and <see cref="BoundedContextExtensions"/>.
/// </summary>
public class BoundedContextGuardTests
{
    // Configure throws InvalidOperationException (not ArgumentNullException) on a null collection, so a
    // test only sees ArgumentNullException("services") when the member's own check fires, not when the
    // next DI call rejects the null collection with the same parameter name.
    private sealed class TestModule : BoundedContextModule
    {
        public override string ContextName => "Test";

        public override void Configure(IServiceCollection services)
        {
            if (services is null)
            {
                throw new InvalidOperationException("Configure was reached with a null service collection.");
            }
        }
    }

    private sealed class TestContractModule : IBoundedContextModule
    {
        public string ContextName => "Test";

        public string? Description => null;

        public IEnumerable<Type> PublishedIntegrationEvents => [];

        public IEnumerable<Type> ConsumedIntegrationEvents => [];

        public IEnumerable<Type> ExposedPorts => [];

        public void Configure(IServiceCollection services)
        {
            if (services is null)
            {
                throw new InvalidOperationException("Configure was reached with a null service collection.");
            }
        }
    }

    private static void ShouldRejectBlank(Action<string> call, string paramName)
    {
        Should.Throw<ArgumentNullException>(() => call(null!)).ParamName.ShouldBe(paramName);
        Should.Throw<ArgumentException>(() => call(string.Empty)).ParamName.ShouldBe(paramName);
        Should.Throw<ArgumentException>(() => call("   ")).ParamName.ShouldBe(paramName);
    }

    [Fact]
    public void BoundedContextAttribute_BlankContextName_Throws()
        => ShouldRejectBlank(name => _ = new BoundedContextAttribute(name), "contextName");

    [Fact]
    public void AddRelation_BlankUpstream_Throws()
        => ShouldRejectBlank(
            name => new ContextMap().AddRelation(name, "B", ContextRelationship.Conformist),
            "upstream");

    [Fact]
    public void AddRelation_BlankDownstream_Throws()
        => ShouldRejectBlank(
            name => new ContextMap().AddRelation("A", name, ContextRelationship.Conformist),
            "downstream");

    [Fact]
    public void AddSharedKernel_BlankContext1_Throws()
        => ShouldRejectBlank(name => new ContextMap().AddSharedKernel(name, "B", "Kernel"), "context1");

    [Fact]
    public void AddSharedKernel_BlankContext2_Throws()
        => ShouldRejectBlank(name => new ContextMap().AddSharedKernel("A", name, "Kernel"), "context2");

    [Fact]
    public void AddSharedKernel_BlankKernelName_Throws()
        => ShouldRejectBlank(name => new ContextMap().AddSharedKernel("A", "B", name), "kernelName");

    [Fact]
    public void AddCustomerSupplier_BlankSupplier_Throws()
        => ShouldRejectBlank(name => new ContextMap().AddCustomerSupplier(name, "B"), "supplier");

    [Fact]
    public void AddCustomerSupplier_BlankCustomer_Throws()
        => ShouldRejectBlank(name => new ContextMap().AddCustomerSupplier("A", name), "customer");

    [Fact]
    public void AddPublishedLanguage_BlankPublisher_Throws()
        => ShouldRejectBlank(name => new ContextMap().AddPublishedLanguage(name, "B"), "publisher");

    [Fact]
    public void AddPublishedLanguage_BlankSubscriber_Throws()
        => ShouldRejectBlank(name => new ContextMap().AddPublishedLanguage("A", name), "subscriber");

    [Fact]
    public void GetRelationsFor_BlankContextName_Throws()
        => ShouldRejectBlank(name => new ContextMap().GetRelationsFor(name), "contextName");

    [Fact]
    public void GetUpstreamDependencies_BlankContextName_Throws()
        => ShouldRejectBlank(name => new ContextMap().GetUpstreamDependencies(name), "contextName");

    [Fact]
    public void GetDownstreamConsumers_BlankContextName_Throws()
        => ShouldRejectBlank(name => new ContextMap().GetDownstreamConsumers(name), "contextName");

    [Fact]
    public void AddContext_NullContext_Throws()
        => Should.Throw<ArgumentNullException>(() => new BoundedContextValidator().AddContext(null!))
            .ParamName.ShouldBe("context");

    [Fact]
    public void AddBoundedContext_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => BoundedContextExtensions.AddBoundedContext<TestModule>(null!))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddBoundedContextModule_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => BoundedContextExtensions.AddBoundedContextModule<TestContractModule>(null!))
            .ParamName.ShouldBe("services");

    // With a factory the null collection is only used by services.AddSingleton, which throws the same
    // ArgumentNullException("services"), so this test cannot tell the member's own check from the DI
    // extension's; it still pins the exception type and parameter name of the public contract.
    [Fact]
    public void AddBoundedContext_Factory_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => BoundedContextExtensions.AddBoundedContext<TestModule>(null!, _ => new TestModule()))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddBoundedContext_Factory_NullFactory_Throws()
        => Should.Throw<ArgumentNullException>(
                () => new ServiceCollection().AddBoundedContext<TestModule>(null!))
            .ParamName.ShouldBe("factory");

    [Fact]
    public void AddBoundedContextsFromAssembly_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(
                () => BoundedContextExtensions.AddBoundedContextsFromAssembly(null!, typeof(BoundedContextGuardTests).Assembly))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddBoundedContextsFromAssembly_NullAssembly_Throws()
        => Should.Throw<ArgumentNullException>(
                () => new ServiceCollection().AddBoundedContextsFromAssembly(null!))
            .ParamName.ShouldBe("assembly");

    [Fact]
    public void GetBoundedContextName_NullType_Throws()
        => Should.Throw<ArgumentNullException>(() => BoundedContextExtensions.GetBoundedContextName(null!))
            .ParamName.ShouldBe("type");

    [Fact]
    public void GetTypesInBoundedContext_NullAssembly_Throws()
        => Should.Throw<ArgumentNullException>(
                () => BoundedContextExtensions.GetTypesInBoundedContext(null!, "Orders"))
            .ParamName.ShouldBe("assembly");

    [Fact]
    public void GetTypesInBoundedContext_BlankContextName_Throws()
        => ShouldRejectBlank(
            name => typeof(BoundedContextGuardTests).Assembly.GetTypesInBoundedContext(name),
            "contextName");
}
