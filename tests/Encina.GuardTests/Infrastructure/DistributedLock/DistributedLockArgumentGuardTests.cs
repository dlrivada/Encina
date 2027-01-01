namespace Encina.GuardTests.Infrastructure.DistributedLock;

/// <summary>
/// Guard tests for the registration extensions of the core, in-memory and SQL Server distributed lock
/// packages and for the <c>resource</c> argument of <see cref="SqlServerDistributedLockProvider"/>.
/// </summary>
public sealed class DistributedLockArgumentGuardTests
{
    private const string ConnectionString = "Server=.;Database=Test;Trusted_Connection=True;";

    #region Registration: core and in-memory

    [Fact]
    public void AddEncinaDistributedLock_NullServices_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;

        var act = () => services.AddEncinaDistributedLock();

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaDistributedLockInMemory_NullServices_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;

        var act = () => services.AddEncinaDistributedLockInMemory();

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("services");
    }

    #endregion

    #region Registration: SQL Server

    [Fact]
    public void AddEncinaDistributedLockSqlServer_NullServices_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;

        var act = () => services.AddEncinaDistributedLockSqlServer(ConnectionString);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaDistributedLockSqlServer_NullConnectionString_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddEncinaDistributedLockSqlServer(null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaDistributedLockSqlServer_EmptyConnectionString_ThrowsArgumentException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddEncinaDistributedLockSqlServer(string.Empty);

        var ex = Should.Throw<ArgumentException>(act);
        ex.ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaDistributedLockSqlServer_WithConfigure_NullConnectionString_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddEncinaDistributedLockSqlServer(null!, _ => { });

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("connectionString");
    }

    [Fact]
    public void AddEncinaDistributedLockSqlServer_WithConfigure_NullConfigure_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddEncinaDistributedLockSqlServer(ConnectionString, null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("configure");
    }

    #endregion

    #region SqlServerDistributedLockProvider: resource

    [Fact]
    public async Task TryAcquireAsync_NullResource_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();

        var act = () => provider.TryAcquireAsync(
            null!,
            TimeSpan.FromMinutes(1),
            TimeSpan.FromSeconds(5),
            TimeSpan.FromMilliseconds(100),
            CancellationToken.None);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("resource");
    }

    [Fact]
    public async Task AcquireAsync_NullResource_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();

        var act = () => provider.AcquireAsync(null!, TimeSpan.FromMinutes(1), CancellationToken.None);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("resource");
    }

    [Fact]
    public async Task IsLockedAsync_NullResource_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();

        var act = () => provider.IsLockedAsync(null!, CancellationToken.None);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("resource");
    }

    [Fact]
    public async Task ExtendAsync_NullResource_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();

        var act = () => provider.ExtendAsync(null!, TimeSpan.FromMinutes(5), CancellationToken.None);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("resource");
    }

    #endregion

    private static SqlServerDistributedLockProvider CreateProvider() =>
        new(
            Options.Create(new SqlServerLockOptions { ConnectionString = ConnectionString }),
            NullLogger<SqlServerDistributedLockProvider>.Instance);
}
