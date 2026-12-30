using Encina.EntityFrameworkCore.SoftDelete;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Encina.GuardTests.EntityFrameworkCore.SoftDelete;

/// <summary>
/// Guard clause tests for <see cref="SoftDeleteInterceptor"/>.
/// </summary>
[Trait("Category", "Guard")]
[Trait("Provider", "EntityFrameworkCore")]
public sealed class SoftDeleteInterceptorGuardTests
{
    #region Constructor Guards

    [Fact]
    public void Constructor_NullServiceProvider_ThrowsArgumentNullException()
    {
        // Arrange
        IServiceProvider serviceProvider = null!;
        var options = new SoftDeleteInterceptorOptions();
        var timeProvider = TimeProvider.System;
        var logger = Substitute.For<ILogger<SoftDeleteInterceptor>>();

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new SoftDeleteInterceptor(serviceProvider, options, timeProvider, logger));
        ex.ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var serviceProvider = Substitute.For<IServiceProvider>();
        SoftDeleteInterceptorOptions options = null!;
        var timeProvider = TimeProvider.System;
        var logger = Substitute.For<ILogger<SoftDeleteInterceptor>>();

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new SoftDeleteInterceptor(serviceProvider, options, timeProvider, logger));
        ex.ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        // Arrange
        var serviceProvider = Substitute.For<IServiceProvider>();
        var options = new SoftDeleteInterceptorOptions();
        TimeProvider timeProvider = null!;
        var logger = Substitute.For<ILogger<SoftDeleteInterceptor>>();

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new SoftDeleteInterceptor(serviceProvider, options, timeProvider, logger));
        ex.ParamName.ShouldBe("timeProvider");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        // Arrange
        var serviceProvider = Substitute.For<IServiceProvider>();
        var options = new SoftDeleteInterceptorOptions();
        var timeProvider = TimeProvider.System;
        ILogger<SoftDeleteInterceptor> logger = null!;

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new SoftDeleteInterceptor(serviceProvider, options, timeProvider, logger));
        ex.ParamName.ShouldBe("logger");
    }

    #endregion

    #region Valid-argument cases

    [Fact]
    public void SavingChanges_NullContext_ReturnsResultUntouched()
    {
        // Arrange
        var interceptor = CreateInterceptor(new SoftDeleteInterceptorOptions());
        var eventData = CreateEventData(null);
        var result = InterceptionResult<int>.SuppressWithResult(7);

        // Act
        var returned = interceptor.SavingChanges(eventData, result);

        // Assert
        returned.HasResult.ShouldBeTrue();
        returned.Result.ShouldBe(7);
    }

    [Fact]
    public async Task SavingChangesAsync_NullContext_ReturnsResultUntouched()
    {
        // Arrange
        var interceptor = CreateInterceptor(new SoftDeleteInterceptorOptions());
        var eventData = CreateEventData(null);
        var result = InterceptionResult<int>.SuppressWithResult(7);

        // Act
        var returned = await interceptor.SavingChangesAsync(eventData, result);

        // Assert
        returned.HasResult.ShouldBeTrue();
        returned.Result.ShouldBe(7);
    }

    private static SoftDeleteInterceptor CreateInterceptor(SoftDeleteInterceptorOptions options) =>
        new(
            Substitute.For<IServiceProvider>(),
            options,
            TimeProvider.System,
            Substitute.For<ILogger<SoftDeleteInterceptor>>());

    private static DbContextEventData CreateEventData(DbContext? context) =>
        new(null!, static (_, _) => string.Empty, context);

    #endregion
}
