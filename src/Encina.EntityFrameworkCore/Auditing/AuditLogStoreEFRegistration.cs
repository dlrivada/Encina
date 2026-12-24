namespace Encina.EntityFrameworkCore.Auditing;

/// <summary>
/// Marks that <c>UseAuditLogStore</c> registered the built-in <see cref="AuditLogStoreEF"/>, so the
/// <see cref="AuditInterceptor"/> can build it over the context being saved (#2477) even for contexts whose options
/// come from the root provider, where the scoped store cannot be resolved.
/// </summary>
internal sealed class AuditLogStoreEFRegistration;
