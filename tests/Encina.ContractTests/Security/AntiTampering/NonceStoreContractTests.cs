using Encina.Security.AntiTampering.Abstractions;
using Encina.Security.AntiTampering.Nonce;
using Encina.Testing.Fakes.Providers;
using Microsoft.Extensions.Time.Testing;

namespace Encina.ContractTests.Security.AntiTampering;

/// <summary>
/// The sequential behavior every <see cref="INonceStore"/> must show, whatever its storage.
/// Concurrent atomicity of the add is out of scope here (#3432).
/// </summary>
/// <remarks>
/// Every instant comes from <see cref="Clock"/>, so expiry is driven without sleeps.
/// </remarks>
[Trait("Category", "Contract")]
public abstract class NonceStoreContract
{
    private const string Nonce = "nonce-1";

    // Shorter than the 5-minute cleanup sweep of InMemoryNonceStore, so the facts below prove that the add
    // itself honours the expiry instead of relying on the sweep to have removed the entry.
    private static readonly TimeSpan Expiry = TimeSpan.FromMinutes(2);

    /// <summary>The controllable clock the store under test reads.</summary>
    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));

    /// <summary>The store under test.</summary>
    protected abstract INonceStore Store { get; }

    [Fact]
    public async Task TryAddAsync_NewNonce_ReturnsTrueAndTheNonceExists()
    {
        (await Store.ExistsAsync(Nonce)).ShouldBeFalse();

        var added = await Store.TryAddAsync(Nonce, Expiry);

        added.ShouldBeTrue();
        (await Store.ExistsAsync(Nonce)).ShouldBeTrue();
    }

    [Fact]
    public async Task TryAddAsync_SameNonceBeforeExpiry_ReturnsFalse()
    {
        await Store.TryAddAsync(Nonce, Expiry);
        Clock.Advance(Expiry - TimeSpan.FromSeconds(1));

        var added = await Store.TryAddAsync(Nonce, Expiry);

        added.ShouldBeFalse();
        (await Store.ExistsAsync(Nonce)).ShouldBeTrue();
    }

    [Fact]
    public async Task TryAddAsync_RefusedReplay_DoesNotExtendTheExpiry()
    {
        await Store.TryAddAsync(Nonce, Expiry);
        Clock.Advance(Expiry / 2);
        await Store.TryAddAsync(Nonce, Expiry);
        Clock.Advance(Expiry / 2);

        (await Store.ExistsAsync(Nonce)).ShouldBeFalse();
    }

    [Fact]
    public async Task TryAddAsync_DifferentNonce_ReturnsTrue()
    {
        await Store.TryAddAsync(Nonce, Expiry);

        (await Store.TryAddAsync("nonce-2", Expiry)).ShouldBeTrue();
    }

    [Fact]
    public async Task TryAddAsync_AfterExpiry_AcceptsTheNonceAgain()
    {
        await Store.TryAddAsync(Nonce, Expiry);
        Clock.Advance(Expiry);

        (await Store.ExistsAsync(Nonce)).ShouldBeFalse();
        (await Store.TryAddAsync(Nonce, Expiry)).ShouldBeTrue();
        (await Store.TryAddAsync(Nonce, Expiry)).ShouldBeFalse();
    }

    [Fact]
    public async Task TryAddAsync_AfterExpiryWithoutAnExistsCheck_AcceptsTheNonceAgain()
    {
        await Store.TryAddAsync(Nonce, Expiry);
        Clock.Advance(Expiry);

        (await Store.TryAddAsync(Nonce, Expiry)).ShouldBeTrue();
    }

    [Fact]
    public async Task TryAddAsync_NullNonce_Throws()
    {
        await Should.ThrowAsync<ArgumentNullException>(async () => await Store.TryAddAsync(null!, Expiry));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TryAddAsync_EmptyOrWhitespaceNonce_Throws(string nonce)
    {
        await Should.ThrowAsync<ArgumentException>(async () => await Store.TryAddAsync(nonce, Expiry));
    }

    [Fact]
    public async Task ExistsAsync_NullNonce_Throws()
    {
        await Should.ThrowAsync<ArgumentNullException>(async () => await Store.ExistsAsync(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ExistsAsync_EmptyOrWhitespaceNonce_Throws(string nonce)
    {
        await Should.ThrowAsync<ArgumentException>(async () => await Store.ExistsAsync(nonce));
    }
}

/// <summary>Runs <see cref="NonceStoreContract"/> against <see cref="InMemoryNonceStore"/>.</summary>
public sealed class InMemoryNonceStoreContractTests : NonceStoreContract, IDisposable
{
    private readonly InMemoryNonceStore _store;

    public InMemoryNonceStoreContractTests() => _store = new InMemoryNonceStore(Clock);

    protected override INonceStore Store => _store;

    public void Dispose() => _store.Dispose();
}

/// <summary>
/// Runs <see cref="NonceStoreContract"/> against <see cref="DistributedCacheNonceStore"/> over an in-memory
/// cache provider that reads the same clock.
/// </summary>
public sealed class DistributedCacheNonceStoreContractTests : NonceStoreContract, IDisposable
{
    private readonly FakeCacheProvider _cache;
    private readonly DistributedCacheNonceStore _store;

    public DistributedCacheNonceStoreContractTests()
    {
        _cache = new FakeCacheProvider(timeProvider: Clock);
        _store = new DistributedCacheNonceStore(_cache);
    }

    protected override INonceStore Store => _store;

    public void Dispose() => _cache.Dispose();
}
