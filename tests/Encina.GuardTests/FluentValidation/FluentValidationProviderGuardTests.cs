using Encina.FluentValidation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using EncinaValidation = global::Encina.Validation;

namespace Encina.GuardTests.FluentValidation;

/// <summary>
/// Guard tests for <see cref="FluentValidationProvider"/>: the explicit argument checks of the constructor
/// and <c>ValidateAsync</c>, plus the valid paths of the nullable request-context members.
/// </summary>
public class FluentValidationProviderGuardTests
{
    // ---- Constructor ----

    [Fact]
    public void Constructor_NullServiceProvider_ThrowsArgumentNullException()
    {
        var act = () => new FluentValidationProvider(null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("serviceProvider");
    }

    // ---- ValidateAsync ----

    [Fact]
    public async Task ValidateAsync_NullRequest_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();

        var act = async () => await provider.ValidateAsync<TestRequest>(
            null!, Substitute.For<IRequestContext>(), CancellationToken.None);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task ValidateAsync_NullContext_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();

        var act = async () => await provider.ValidateAsync(
            new TestRequest { Name = "x" }, null!, CancellationToken.None);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("context");
    }

    [Fact]
    public async Task ValidateAsync_NoValidatorsRegistered_ReturnsSuccess()
    {
        var provider = CreateProvider();

        var result = await provider.ValidateAsync(
            new TestRequest { Name = "x" }, Substitute.For<IRequestContext>(), CancellationToken.None);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task ValidateAsync_NullableContextMembersAreNull_StillValidates()
    {
        var provider = CreateProvider(new NameRequiredValidator());
        var context = RequestContext.CreateForTest(tenantId: null, correlationId: "corr-1");

        var result = await provider.ValidateAsync(
            new TestRequest { Name = string.Empty }, context, CancellationToken.None);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(TestRequest.Name));
    }

    [Fact]
    public async Task ValidateAsync_TenantPresent_PassesCorrelationAndTenantToTheValidatorContext()
    {
        var capture = new ContextCapturingValidator();
        var provider = CreateProvider(capture);
        var context = RequestContext.CreateForTest(tenantId: "tenant-1", correlationId: "corr-2");

        var result = await provider.ValidateAsync(
            new TestRequest { Name = "ok" }, context, CancellationToken.None);

        result.IsValid.ShouldBeTrue();
        capture.Seen.ShouldNotBeNull();
        capture.Seen!["CorrelationId"].ShouldBe("corr-2");
        capture.Seen["TenantId"].ShouldBe("tenant-1");
        capture.Seen.ContainsKey("UserId").ShouldBeFalse();
    }

    private static FluentValidationProvider CreateProvider(params IValidator<TestRequest>[] validators)
    {
        var services = new ServiceCollection();
        foreach (var validator in validators)
        {
            services.AddSingleton(validator);
        }

        return new FluentValidationProvider(services.BuildServiceProvider());
    }

    public sealed class TestRequest
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class NameRequiredValidator : AbstractValidator<TestRequest>
    {
        public NameRequiredValidator() => RuleFor(r => r.Name).NotEmpty();
    }

    private sealed class ContextCapturingValidator : AbstractValidator<TestRequest>
    {
        public Dictionary<string, object>? Seen { get; private set; }

        public ContextCapturingValidator() =>
            RuleFor(r => r).Custom((_, ctx) => Seen = new Dictionary<string, object>(ctx.RootContextData));
    }
}
