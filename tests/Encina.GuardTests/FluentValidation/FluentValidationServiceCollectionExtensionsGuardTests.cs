using System.Reflection;
using Encina.FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using EncinaValidation = global::Encina.Validation;

namespace Encina.GuardTests.FluentValidation;

/// <summary>
/// Guard tests for the <c>AddEncinaFluentValidation</c> overloads: null <c>services</c>, null or empty
/// <c>assemblies</c>, and the valid registration path.
/// </summary>
public class FluentValidationServiceCollectionExtensionsGuardTests
{
    [Fact]
    public void AddEncinaFluentValidation_NullServices_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;

        var act = () => services.AddEncinaFluentValidation(typeof(FluentValidationProvider).Assembly);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaFluentValidation_WithLifetime_NullServices_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;

        var act = () => services.AddEncinaFluentValidation(
            ServiceLifetime.Scoped, typeof(FluentValidationProvider).Assembly);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaFluentValidation_NullAssemblies_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddEncinaFluentValidation(null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("assemblies");
    }

    [Fact]
    public void AddEncinaFluentValidation_EmptyAssemblies_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddEncinaFluentValidation(Array.Empty<Assembly>());

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("assemblies");
    }

    [Fact]
    public void AddEncinaFluentValidation_WithLifetime_NullAssemblies_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddEncinaFluentValidation(ServiceLifetime.Scoped, null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("assemblies");
    }

    [Fact]
    public void AddEncinaFluentValidation_WithLifetime_EmptyAssemblies_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddEncinaFluentValidation(ServiceLifetime.Scoped, Array.Empty<Assembly>());

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("assemblies");
    }

    [Fact]
    public void AddEncinaFluentValidation_ValidArguments_RegistersProviderAndReturnsSameCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddEncinaFluentValidation(typeof(FluentValidationProvider).Assembly);

        result.ShouldBeSameAs(services);
        services.ShouldContain(d =>
            d.ServiceType == typeof(EncinaValidation.IValidationProvider) &&
            d.ImplementationType == typeof(FluentValidationProvider));
    }

    [Fact]
    public void AddEncinaFluentValidation_WithLifetime_ValidArguments_RegistersProviderAndReturnsSameCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddEncinaFluentValidation(
            ServiceLifetime.Scoped, typeof(FluentValidationProvider).Assembly);

        result.ShouldBeSameAs(services);
        services.ShouldContain(d =>
            d.ServiceType == typeof(EncinaValidation.IValidationProvider) &&
            d.ImplementationType == typeof(FluentValidationProvider));
    }
}
