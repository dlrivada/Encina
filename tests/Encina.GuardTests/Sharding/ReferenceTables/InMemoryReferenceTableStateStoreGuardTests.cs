using Encina.Sharding.ReferenceTables;

namespace Encina.GuardTests.Sharding.ReferenceTables;

/// <summary>
/// Guard clause tests for <see cref="InMemoryReferenceTableStateStore"/>.
/// </summary>
public sealed class InMemoryReferenceTableStateStoreGuardTests
{
    private readonly InMemoryReferenceTableStateStore _store = new();

    [Fact]
    public void GetLastHashAsync_NullEntityType_ThrowsArgumentNullException()
    {
        // Act
        var act = () => _store.GetLastHashAsync(null!);

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("entityType");
    }

    [Fact]
    public void SaveHashAsync_NullEntityType_ThrowsArgumentNullException()
    {
        // Act
        var act = () => _store.SaveHashAsync(null!, "hash");

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("entityType");
    }

    [Fact]
    public void SaveHashAsync_NullHash_ThrowsArgumentNullException()
    {
        // Act
        var act = () => _store.SaveHashAsync(typeof(string), null!);

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("hash");
    }

    [Fact]
    public void GetLastReplicationTimeAsync_NullEntityType_ThrowsArgumentNullException()
    {
        // Act
        var act = () => _store.GetLastReplicationTimeAsync(null!);

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("entityType");
    }

    [Fact]
    public void SaveReplicationTimeAsync_NullEntityType_ThrowsArgumentNullException()
    {
        // Act
        var act = () => _store.SaveReplicationTimeAsync(null!, new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc));

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("entityType");
    }
}
