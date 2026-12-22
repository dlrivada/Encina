using System.Reflection;

using Encina.Compliance.DataResidency.Attributes;

namespace Encina.Compliance.DataResidency;

/// <summary>
/// The single derivation of the data category of a request type, shared by policy seeding
/// (<see cref="DataResidencyAutoRegistrationHostedService"/>), the pipeline behavior and the region router,
/// so a policy is seeded and looked up under the same key.
/// </summary>
/// <remarks>
/// Precedence: <c>[DataResidency(DataCategory = ...)]</c>, then
/// <c>[NoCrossBorderTransfer(DataCategory = ...)]</c>, then the default, which is the type's full name
/// (<see cref="Type.FullName"/>, with <c>+</c> separating a nested type from its container). The default is
/// unique per type, so two types that share a short name (for example nested <c>Command</c> types) never
/// share a category.
/// </remarks>
internal static class DataResidencyCategoryResolver
{
    /// <summary>
    /// Derives the data category of <paramref name="requestType"/> from its attributes, falling back to the default.
    /// </summary>
    /// <param name="requestType">The request (or entity) type.</param>
    /// <returns>The data category used for policy seeding and lookup.</returns>
    internal static string Resolve(Type requestType)
    {
        ArgumentNullException.ThrowIfNull(requestType);

        return Resolve(
            requestType.GetCustomAttribute<DataResidencyAttribute>()?.DataCategory,
            requestType.GetCustomAttribute<NoCrossBorderTransferAttribute>()?.DataCategory,
            requestType);
    }

    /// <summary>
    /// Derives the data category from already-read attribute categories, falling back to the default.
    /// </summary>
    /// <param name="residencyCategory">The category of <c>[DataResidency]</c>, or <c>null</c>.</param>
    /// <param name="noCrossBorderCategory">The category of <c>[NoCrossBorderTransfer]</c>, or <c>null</c>.</param>
    /// <param name="requestType">The request (or entity) type that supplies the default.</param>
    /// <returns>The data category used for policy seeding and lookup.</returns>
    internal static string Resolve(string? residencyCategory, string? noCrossBorderCategory, Type requestType)
    {
        ArgumentNullException.ThrowIfNull(requestType);

        return residencyCategory ?? noCrossBorderCategory ?? DefaultFor(requestType);
    }

    /// <summary>
    /// The default category of a type: its full name, unique per type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see cref="Type.FullName"/>, or <see cref="MemberInfo.Name"/> for a type without a full name.</returns>
    internal static string DefaultFor(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type.FullName ?? type.Name;
    }
}
