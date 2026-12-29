using Encina.DomainModeling;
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

    [Fact]
    public void SavingChanges_Disabled_LeavesDeletedEntityDeleted()
    {
        // Arrange
        using var context = CreateContext();
        var doc = TrackDeletedDocument(context);
        var interceptor = CreateInterceptor(new SoftDeleteInterceptorOptions { Enabled = false });

        // Act
        interceptor.SavingChanges(CreateEventData(context), default);

        // Assert
        context.Entry(doc).State.ShouldBe(EntityState.Deleted);
        doc.IsDeleted.ShouldBeFalse();
    }

    [Fact]
    public void SavingChanges_EnabledWithDeletedEntity_ConvertsToSoftDelete()
    {
        // Arrange
        using var context = CreateContext();
        var doc = TrackDeletedDocument(context);
        var interceptor = CreateInterceptor(new SoftDeleteInterceptorOptions { LogSoftDeletes = true });

        // Act
        interceptor.SavingChanges(CreateEventData(context), default);

        // Assert
        context.Entry(doc).State.ShouldBe(EntityState.Modified);
        doc.IsDeleted.ShouldBeTrue();
        doc.DeletedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public async Task SavingChangesAsync_EnabledWithDeletedEntity_ConvertsToSoftDelete()
    {
        // Arrange
        using var context = CreateContext();
        var doc = TrackDeletedDocument(context);
        var interceptor = CreateInterceptor(new SoftDeleteInterceptorOptions());

        // Act
        await interceptor.SavingChangesAsync(CreateEventData(context), default);

        // Assert
        context.Entry(doc).State.ShouldBe(EntityState.Modified);
        doc.IsDeleted.ShouldBeTrue();
    }

    [Fact]
    public void SavingChanges_ServiceProviderThrows_StillSoftDeletesAnonymously()
    {
        // Arrange
        using var context = CreateContext();
        var doc = TrackDeletedDocument(context);
        var serviceProvider = Substitute.For<IServiceProvider>();
        serviceProvider.GetService(Arg.Any<Type>()).Returns(_ => throw new InvalidOperationException("boom"));
        var interceptor = new SoftDeleteInterceptor(
            serviceProvider,
            new SoftDeleteInterceptorOptions(),
            TimeProvider.System,
            Substitute.For<ILogger<SoftDeleteInterceptor>>());

        // Act
        interceptor.SavingChanges(CreateEventData(context), default);

        // Assert
        doc.IsDeleted.ShouldBeTrue();
        doc.DeletedBy.ShouldBeNull();
    }

    private static SoftDeleteInterceptor CreateInterceptor(SoftDeleteInterceptorOptions options) =>
        new(
            Substitute.For<IServiceProvider>(),
            options,
            TimeProvider.System,
            Substitute.For<ILogger<SoftDeleteInterceptor>>());

    private static DbContextEventData CreateEventData(DbContext? context) =>
        new(null!, static (_, _) => string.Empty, context);

    private static SoftDeleteGuardDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<SoftDeleteGuardDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static SoftDeleteGuardDocument TrackDeletedDocument(SoftDeleteGuardDbContext context)
    {
        var doc = new SoftDeleteGuardDocument { Id = 1, Name = "doc" };
        context.Documents.Add(doc);
        context.SaveChanges();
        context.Documents.Remove(doc);
        return doc;
    }

    #endregion

    internal sealed class SoftDeleteGuardDocument : ISoftDeletableEntity
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsDeleted { get; set; }

        public DateTime? DeletedAtUtc { get; set; }

        public string? DeletedBy { get; set; }
    }

    internal sealed class SoftDeleteGuardDbContext(DbContextOptions<SoftDeleteGuardDbContext> options) : DbContext(options)
    {
        public DbSet<SoftDeleteGuardDocument> Documents => Set<SoftDeleteGuardDocument>();
    }
}
