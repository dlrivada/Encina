using System.Runtime.CompilerServices;
using Encina.OpenTelemetry;
using Encina.OpenTelemetry.Behaviors;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.OpenTelemetry;

/// <summary>
/// An application that only adds <c>AddEncinaOpenTelemetry</c> must still stream: the messaging enricher it registers
/// by default only observes, so it is declared <see cref="StreamNeutralAttribute"/> (#5002).
/// </summary>
public sealed class StreamNeutralRegistrationTests
{
    private sealed record Export : IStreamRequest<int>;

    private sealed class ExportHandler : IStreamRequestHandler<Export, int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            Export request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return Right<EncinaError, int>(1);
            yield return Right<EncinaError, int>(2);
        }
    }

    private static async Task<List<Either<EncinaError, int>>> StreamAsync(Action<EncinaOpenTelemetryOptions>? configure)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncina();
        services.AddEncinaOpenTelemetry(configure);
        services.AddScoped<IStreamRequestHandler<Export, int>, ExportHandler>();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();

        var results = new List<Either<EncinaError, int>>();
        await foreach (var result in encina.Stream(new Export(), TestContext.Current.CancellationToken))
        {
            results.Add(result);
        }

        return results;
    }

    [Fact]
    public async Task Stream_WithDefaultOpenTelemetryRegistration_YieldsTheHandlerItems()
    {
        var results = await StreamAsync(configure: null);

        results.Select(r => r.Match(Right: v => v, Left: _ => -1)).ShouldBe([1, 2]);
    }

    [Fact]
    public void MessagingEnricherBehavior_IsDeclaredStreamNeutral()
    {
        var attribute = typeof(MessagingEnricherPipelineBehavior<,>)
            .GetCustomAttributes(typeof(StreamNeutralAttribute), inherit: false)
            .ShouldHaveSingleItem()
            .ShouldBeOfType<StreamNeutralAttribute>();

        attribute.Reason.ShouldNotBeNullOrWhiteSpace();
    }
}
