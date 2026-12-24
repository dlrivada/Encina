using Encina.Tenancy;

namespace Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.Tenancy;

/// <summary>
/// Tenant provider that resolves the current tenant id against a real <see cref="ITenantStore"/>,
/// the way the default provider does: an id the store does not know has no <see cref="TenantInfo"/>.
/// </summary>
public sealed class StoreBackedTenantProvider : ITenantProvider
{
    private readonly ITenantStore _store;
    private readonly string? _tenantId;

    public StoreBackedTenantProvider(ITenantStore store, string? tenantId)
    {
        _store = store;
        _tenantId = tenantId;
    }

    public string? GetCurrentTenantId() => _tenantId;

    public async ValueTask<TenantInfo?> GetCurrentTenantAsync(CancellationToken cancellationToken = default)
        => string.IsNullOrWhiteSpace(_tenantId)
            ? null
            : await _store.GetTenantAsync(_tenantId, cancellationToken);
}
