namespace Encina.Compliance.DataResidency.Attributes;

/// <summary>
/// Declares that this request may run only in the home region of the deployment,
/// <see cref="DataResidencyOptions.DefaultRegion"/>.
/// </summary>
/// <remarks>
/// <para>
/// When applied to a request type, the <see cref="DataResidencyPipelineBehavior{TRequest, TResponse}"/>
/// denies the request (error code <c>residency.region_not_allowed</c>) when the current region is not
/// the home region of the deployment, <see cref="DataResidencyOptions.DefaultRegion"/>, and also when no
/// home region is configured (in <see cref="DataResidencyEnforcementMode.Block"/> mode options validation
/// already fails when the options are first resolved without a <c>DefaultRegion</c>, so that case arises only in
/// <see cref="DataResidencyEnforcementMode.Warn"/> mode). The attribute works without <see cref="DataResidencyAttribute"/> and
/// without a stored policy, and a later policy change cannot relax it. <see cref="DefaultRegionRouter"/>
/// applies the same rule. The denial does not depend on the enforcement mode: <see cref="DataResidencyEnforcementMode.Block"/>
/// and <see cref="DataResidencyEnforcementMode.Warn"/> both deny; only <see cref="DataResidencyEnforcementMode.Disabled"/>
/// switches the pipeline behavior off and checks nothing. When the current region cannot be resolved,
/// a request with this attribute is denied with the region-not-resolved error in <c>Warn</c> mode too
/// (without the attribute, <c>Warn</c> lets the request through).
/// </para>
/// <para>
/// <see cref="DataResidencyOptions.DefaultRegion"/> therefore has a double role: it is the default
/// region of the deployment and the home region that this attribute requires. The attribute decides
/// where the request may run; it does not stop the handler's own code from calling a service in
/// another region.
/// </para>
/// <para>
/// Limit: the default <see cref="IRegionContextProvider"/> reports <see cref="DataResidencyOptions.DefaultRegion"/>
/// itself as the current region, so with <c>DefaultRegion</c> set and the default provider the check never
/// denies. It denies only with a custom provider that resolves another region (or none).
/// The region must come from host configuration or cloud metadata, never from a client-supplied value (#3369).
/// </para>
/// <para>
/// This attribute is useful for highly sensitive data categories (e.g., national security,
/// health records in certain jurisdictions) that must be processed only in the home region,
/// regardless of adequacy decisions, SCCs, or other transfer mechanisms.
/// </para>
/// <para>
/// Per GDPR Article 49(1), derogations from the general cross-border transfer rules
/// may apply in specific situations. This attribute does not model them: it requires the home region and
/// offers no exception, and it does not control what the handler's own code does with the data.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Strict no-transfer policy for classified data
/// [NoCrossBorderTransfer(
///     DataCategory = "classified-records",
///     Reason = "National security regulation prohibits any cross-border transfer")]
/// public record ProcessClassifiedDocumentCommand(string DocumentId) : ICommand;
///
/// // Simple no-transfer constraint
/// [NoCrossBorderTransfer]
/// public record UpdateLocalHealthRecordCommand(string PatientId) : ICommand;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class NoCrossBorderTransferAttribute : Attribute
{
    /// <summary>
    /// Gets or sets the data category for policy association.
    /// </summary>
    /// <remarks>
    /// If not set, the pipeline behavior derives the category from the request type's full name; <c>[DataResidency(DataCategory = ...)]</c> takes precedence when both are set.
    /// </remarks>
    public string? DataCategory { get; set; }

    /// <summary>
    /// Gets or sets the reason for the no-cross-border restriction.
    /// </summary>
    /// <remarks>
    /// Documents the legal or business justification for prohibiting cross-border transfers.
    /// Per GDPR Article 5(2) (accountability), controllers should document the rationale
    /// behind data processing restrictions.
    /// </remarks>
    public string? Reason { get; set; }
}
