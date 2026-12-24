using Encina.Marten.Projections;
using Marten;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Marten.Projections;

/// <summary>
/// Guard tests for <see cref="ReadModelEventApplier"/>.
/// </summary>
public class ReadModelEventApplierGuardTests
{
    private static readonly IDocumentSession Session = Substitute.For<IDocumentSession>();
    private static readonly ProjectionRegistration Registration = new(typeof(object), typeof(object));
    private static readonly ProjectionContext Context = new(Guid.NewGuid(), 1, 0, DateTime.UnixEpoch);

    private static ReadModelEventApplier CreateSut() => new(NullLogger.Instance);

    [Fact]
    public void Constructor_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() => new ReadModelEventApplier(null!))
            .ParamName.ShouldBe("logger");

    [Fact]
    public async Task ApplyAsync_NullSession_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() =>
                CreateSut().ApplyAsync(null!, new object(), new object(), Context, Registration, CancellationToken.None)))
            .ParamName.ShouldBe("session");

    [Fact]
    public async Task ApplyAsync_NullProjection_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() =>
                CreateSut().ApplyAsync(Session, null!, new object(), Context, Registration, CancellationToken.None)))
            .ParamName.ShouldBe("projection");

    [Fact]
    public async Task ApplyAsync_NullDomainEvent_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() =>
                CreateSut().ApplyAsync(Session, new object(), null!, Context, Registration, CancellationToken.None)))
            .ParamName.ShouldBe("domainEvent");

    [Fact]
    public async Task ApplyAsync_NullContext_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() =>
                CreateSut().ApplyAsync(Session, new object(), new object(), null!, Registration, CancellationToken.None)))
            .ParamName.ShouldBe("context");

    [Fact]
    public async Task ApplyAsync_NullRegistration_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() =>
                CreateSut().ApplyAsync(Session, new object(), new object(), Context, null!, CancellationToken.None)))
            .ParamName.ShouldBe("registration");
}
