namespace Encina.Compliance.DataSubjectRights;

/// <summary>
/// The kind of store a <see cref="PersonalDataLocation"/> comes from. It decides how the field is erased.
/// </summary>
/// <remarks>
/// <para>
/// Every <see cref="IPersonalDataLocator"/> sets it on each location it returns. The values start at 1, so an
/// unset value (0) is not a member: the erasure executor refuses a location whose origin is not defined here.
/// </para>
/// </remarks>
public enum PersonalDataOrigin
{
    /// <summary>
    /// The Marten event store: the field is crypto-shredded by destroying the data subject's keys.
    /// </summary>
    EventStore = 1,

    /// <summary>
    /// A store of the application (a table, a document collection): the field is erased by the application's
    /// own <see cref="IDataErasureStrategy"/>.
    /// </summary>
    ApplicationStore = 2,
}
