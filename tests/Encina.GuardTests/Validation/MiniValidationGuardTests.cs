using System.ComponentModel.DataAnnotations;
using Encina.MiniValidator;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;

namespace Encina.GuardTests.Validation;

/// <summary>
/// Guard tests for the Encina.MiniValidator package: <see cref="MiniValidationProvider"/>
/// argument guards and <c>AddMiniValidation</c> registration guard.
/// </summary>
[Trait("Category", "Guard")]
public sealed class MiniValidationGuardTests
{
    private sealed record SampleRequest([property: Required] string? Name);

    [Fact]
    public async Task ValidateAsync_NullRequest_Throws()
    {
        var sut = new MiniValidationProvider();
        var context = Substitute.For<IRequestContext>();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await sut.ValidateAsync<SampleRequest>(null!, context, CancellationToken.None));
        ex.ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task ValidateAsync_NullContext_Throws()
    {
        var sut = new MiniValidationProvider();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await sut.ValidateAsync(new SampleRequest("x"), null!, CancellationToken.None));
        ex.ParamName.ShouldBe("context");
    }

    [Fact]
    public async Task ValidateAsync_ValidRequest_ReturnsSuccess()
    {
        var sut = new MiniValidationProvider();
        var context = Substitute.For<IRequestContext>();

        var result = await sut.ValidateAsync(new SampleRequest("x"), context, CancellationToken.None);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task ValidateAsync_InvalidRequest_ReturnsFailureNamingTheProperty()
    {
        var sut = new MiniValidationProvider();
        var context = Substitute.For<IRequestContext>();

        var result = await sut.ValidateAsync(new SampleRequest(null), context, CancellationToken.None);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(SampleRequest.Name));
    }

    [Fact]
    public void AddMiniValidation_NullServices_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            global::Encina.MiniValidator.ServiceCollectionExtensions.AddMiniValidation(null!));
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddMiniValidation_ValidServices_RegistersProvider()
    {
        var services = new ServiceCollection();

        var returned = services.AddMiniValidation();

        returned.ShouldBeSameAs(services);
        services.ShouldContain(d => d.ServiceType == typeof(IValidationProvider)
            && d.ImplementationType == typeof(MiniValidationProvider));
        services.ShouldContain(d => d.ServiceType == typeof(ValidationOrchestrator));
        services.ShouldContain(d => d.ServiceType == typeof(IPipelineBehavior<,>)
            && d.ImplementationType == typeof(ValidationPipelineBehavior<,>));
    }
}
