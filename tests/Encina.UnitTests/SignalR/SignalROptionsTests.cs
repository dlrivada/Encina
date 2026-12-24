using System.Text.Json;
using Encina.SignalR;

namespace Encina.UnitTests.SignalR;

/// <summary>
/// Tests for the <see cref="SignalROptions"/> class.
/// </summary>
public sealed class SignalROptionsTests
{
    [Fact]
    public void DefaultValues_AreCorrect()
    {
        // Act
        var options = new SignalROptions();

        // Assert
        options.EnableNotificationBroadcast.ShouldBeTrue();
        options.IncludeDetailedErrors.ShouldBeFalse();
        options.JsonSerializerOptions.ShouldBeNull();
    }

    // Regression for #3366: the option was documented as protecting the hub and nothing read it.
    // A removed member can only be asserted absent through reflection.
    [Fact]
    public void Options_HaveNoUnreadAuthorizationPolicyMember()
    {
        typeof(SignalROptions).GetProperty("AuthorizationPolicy").ShouldBeNull();
    }

    [Fact]
    public void EnableNotificationBroadcast_CanBeSet()
    {
        // Arrange
        var options = new SignalROptions();

        // Act
        options.EnableNotificationBroadcast = false;

        // Assert
        options.EnableNotificationBroadcast.ShouldBeFalse();
    }

    [Fact]
    public void IncludeDetailedErrors_CanBeSet()
    {
        // Arrange
        var options = new SignalROptions();

        // Act
        options.IncludeDetailedErrors = true;

        // Assert
        options.IncludeDetailedErrors.ShouldBeTrue();
    }

    [Fact]
    public void JsonSerializerOptions_CanBeSet()
    {
        // Arrange
        var options = new SignalROptions();
        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        // Act
        options.JsonSerializerOptions = jsonOptions;

        // Assert
        options.JsonSerializerOptions.ShouldBeSameAs(jsonOptions);
    }

    [Fact]
    public void EnableNotificationBroadcast_DefaultsToTrue_WhenResolvedFromDI()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddDebug());
        services.AddEncinaSignalR();

        using var sp = services.BuildServiceProvider();

        // Act
        var options = sp.GetRequiredService<IOptions<SignalROptions>>().Value;

        // Assert
        options.EnableNotificationBroadcast.ShouldBeTrue();
    }
}
