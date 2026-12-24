using Encina.Security.PII;
using Encina.Security.PII.Abstractions;
using Encina.Security.PII.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Encina.UnitTests.Security.PII;

/// <summary>
/// Mirrors the container setups of the Security.PII benchmark jobs so a setup that cannot build
/// or run is caught in the unit tests instead of exporting no benchmark results (#5625).
/// </summary>
public sealed class PIIBenchmarkSetupTests
{
    public sealed class SingleFieldEntity
    {
        [PII(PIIType.Email)]
        public string Email { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;
    }

    private static PIIMasker Build(bool withLogging)
    {
        var services = new ServiceCollection();
        if (withLogging)
        {
            services.AddLogging(b => b.SetMinimumLevel(LogLevel.None));
        }

        services.AddEncinaPII(options =>
        {
            options.EnableTracing = false;
            options.EnableMetrics = false;
        });

        var provider = services.BuildServiceProvider();
        return (PIIMasker)provider.GetRequiredService<IPIIMasker>();
    }

    [Fact]
    public void MaskObject_WithLoggingRegistered_RunsOneIteration()
    {
        var masker = Build(withLogging: true);

        var result = masker.MaskObject(new SingleFieldEntity { Email = "user@example.com", Name = "John" });

        result.Email.ShouldNotBe("user@example.com");
    }

    [Fact]
    public void AddEncinaPII_WithoutAddLogging_CannotResolveMasker()
    {
        // The benchmark setups must register logging themselves: PIIMasker needs ILogger<PIIMasker>.
        Should.Throw<InvalidOperationException>(() => Build(withLogging: false));
    }
}
