using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Core.Pipeline;

/// <summary>
/// Guard tests for the ungated-stream refusal of #4927: the opt-out, neutral and counterpart attributes, the global
/// switch and <see cref="UngatedStreamGuard"/>.
/// </summary>
public class UngatedStreamGuardTests
{
    private sealed record Export : IStreamRequest<int>;

    private sealed class ExportHandler : IStreamRequestHandler<Export, int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            Export request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return LanguageExt.Prelude.Right<EncinaError, int>(1);
        }
    }

    public static TheoryData<string> BlankReasons => new() { string.Empty, " ", "\t" };

    #region AllowUngatedStreamAttribute

    [Fact]
    public void AllowUngatedStream_NullReason_ThrowsArgumentNullException()
        => Should.Throw<ArgumentNullException>(() => new AllowUngatedStreamAttribute(null!)).ParamName.ShouldBe("reason");

    [Theory]
    [MemberData(nameof(BlankReasons))]
    public void AllowUngatedStream_BlankReason_ThrowsArgumentException(string reason)
        => Should.Throw<ArgumentException>(() => new AllowUngatedStreamAttribute(reason)).ParamName.ShouldBe("reason");

    [Fact]
    public void AllowUngatedStream_ValidReason_KeepsIt()
        => new AllowUngatedStreamAttribute("public feed").Reason.ShouldBe("public feed");

    #endregion

    #region StreamNeutralAttribute

    [Fact]
    public void StreamNeutral_NullReason_ThrowsArgumentNullException()
        => Should.Throw<ArgumentNullException>(() => new StreamNeutralAttribute(null!)).ParamName.ShouldBe("reason");

    [Theory]
    [MemberData(nameof(BlankReasons))]
    public void StreamNeutral_BlankReason_ThrowsArgumentException(string reason)
        => Should.Throw<ArgumentException>(() => new StreamNeutralAttribute(reason)).ParamName.ShouldBe("reason");

    [Fact]
    public void StreamNeutral_ValidReason_KeepsIt()
        => new StreamNeutralAttribute("logs only").Reason.ShouldBe("logs only");

    #endregion

    #region StreamCounterpartAttribute

    [Fact]
    public void StreamCounterpart_NullRequestStepType_ThrowsArgumentNullException()
        => Should.Throw<ArgumentNullException>(() => new StreamCounterpartAttribute(null!)).ParamName.ShouldBe("requestStepType");

    [Fact]
    public void StreamCounterpart_ValidType_KeepsIt()
        => new StreamCounterpartAttribute(typeof(IPipelineBehavior<,>)).RequestStepType.ShouldBe(typeof(IPipelineBehavior<,>));

    #endregion

    #region EncinaConfiguration.AllowUngatedStreams

    [Fact]
    public void Configuration_AllowUngatedStreams_DefaultsToFalse_AndCanBeSet()
    {
        var configuration = new EncinaConfiguration();
        configuration.AllowUngatedStreams.ShouldBeFalse();

        configuration.AllowUngatedStreams = true;

        configuration.AllowUngatedStreams.ShouldBeTrue();
    }

    #endregion

    #region UngatedStreamGuard

    [Fact]
    public void Settings_NullServices_ThrowsArgumentNullException()
        => Should.Throw<ArgumentNullException>(() => new UngatedStreamGuardSettings(null!)).ParamName.ShouldBe("services");

    [Fact]
    public void Settings_ValidServices_KeepsThem_AndTheSwitchIsOff()
    {
        var services = new ServiceCollection();

        var settings = new UngatedStreamGuardSettings(services);

        settings.Services.ShouldBeSameAs(services);
        settings.AllowUngatedStreams.ShouldBeFalse();
    }

    [Fact]
    public void Guard_NullSettings_ThrowsArgumentNullException()
        => Should.Throw<ArgumentNullException>(() => new UngatedStreamGuard(null!)).ParamName.ShouldBe("settings");

    [Fact]
    public void Guard_EmptyCollection_DoesNotRefuse()
    {
        var guard = new UngatedStreamGuard(new UngatedStreamGuardSettings(new ServiceCollection()));

        guard.TryRefuse(typeof(Export), typeof(int), NullLogger.Instance, out _).ShouldBeFalse();
    }

    [Fact]
    public void Guard_OpenGenericStep_Refuses()
    {
        var services = new ServiceCollection();
        services.AddScoped(typeof(IRequestPreProcessor<>), typeof(List<>));
        var guard = new UngatedStreamGuard(new UngatedStreamGuardSettings(services));

        guard.TryRefuse(typeof(Export), typeof(int), NullLogger.Instance, out var error).ShouldBeTrue();
        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
    }

    [Fact]
    public void Guard_FactoryStep_Refuses_AndSaysItCannotBeDeclared()
    {
        var services = new ServiceCollection();
        services.AddScoped<IRequestPreProcessor<Export>>(_ => null!);
        var guard = new UngatedStreamGuard(new UngatedStreamGuardSettings(services));

        guard.TryRefuse(typeof(Export), typeof(int), NullLogger.Instance, out var error).ShouldBeTrue();
        error.Message.ShouldContain("factory delegate");
    }

    [Fact]
    public async Task Stream_WithAnUngatedStep_ReturnsTheRefusalInsteadOfThrowing()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncina();
        services.AddScoped<IStreamRequestHandler<Export, int>, ExportHandler>();
        services.AddScoped(typeof(IRequestPreProcessor<>), typeof(List<>));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var results = new List<Either<EncinaError, int>>();
        await foreach (var result in scope.ServiceProvider.GetRequiredService<IEncina>().Stream(new Export(), TestContext.Current.CancellationToken))
        {
            results.Add(result);
        }

        results.ShouldHaveSingleItem().IsLeft.ShouldBeTrue();
    }

    [Fact]
    public void Guard_GlobalSwitch_DoesNotRefuse()
    {
        var services = new ServiceCollection();
        services.AddScoped(typeof(IRequestPreProcessor<>), typeof(List<>));
        var guard = new UngatedStreamGuard(new UngatedStreamGuardSettings(services) { AllowUngatedStreams = true });

        guard.TryRefuse(typeof(Export), typeof(int), NullLogger.Instance, out _).ShouldBeFalse();
        guard.GetVerdict(typeof(Export), typeof(int), NullLogger.Instance).Exemption.ShouldBe(UngatedStreamExemption.GlobalSwitch);
    }

    #endregion
}
