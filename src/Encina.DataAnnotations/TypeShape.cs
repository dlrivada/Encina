using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Encina.DataAnnotations;

/// <summary>
/// The members of a type that the graph validation reads, computed once per type.
/// </summary>
internal sealed class TypeShape
{
    private static readonly ConcurrentDictionary<Type, TypeShape> Cache = new();

    private TypeShape(Type type)
    {
        Properties = [.. type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(IsReadable)];
        ParameterRules = FindParameterRules(type, Properties);
    }

    /// <summary>Gets the public readable instance properties, without indexers.</summary>
    public PropertyInfo[] Properties { get; }

    /// <summary>
    /// Gets the validation attributes declared on constructor parameters, keyed by the property
    /// of the same name. A positional record declares its attributes this way. The public
    /// constructors of the type and the public and protected ones of its base types are read.
    /// </summary>
    public IReadOnlyList<(PropertyInfo Property, ValidationAttribute[] Attributes)> ParameterRules { get; }

    public static TypeShape Of(Type type) => Cache.GetOrAdd(type, static t => new TypeShape(t));

    private static bool IsReadable(PropertyInfo property) =>
        property.GetMethod is { IsPublic: true }
        && property.GetIndexParameters().Length == 0
        && !property.PropertyType.IsByRefLike
        && !property.PropertyType.IsByRef
        && !property.PropertyType.IsPointer;

    private static List<(PropertyInfo, ValidationAttribute[])> FindParameterRules(Type type, PropertyInfo[] properties)
    {
        var rules = new List<(PropertyInfo Property, ValidationAttribute Attribute)>();

        foreach (var parameter in Constructors(type).SelectMany(c => c.GetParameters()))
        {
            var attributes = parameter.GetCustomAttributes<ValidationAttribute>(inherit: true).ToArray();
            var property = attributes.Length == 0 ? null : FindProperty(properties, parameter.Name);

            if (property is not null)
            {
                rules.AddRange(attributes.Select(attribute => (property, attribute)));
            }
        }

        // A derived type may declare the same rule again on the parameter it passes down.
        return [.. rules
            .GroupBy(rule => rule.Property, rule => rule.Attribute)
            .Select(group => (group.Key, group.Distinct().ToArray()))];
    }

    private static IEnumerable<ConstructorInfo> Constructors(Type type)
    {
        foreach (var constructor in type.GetConstructors())
        {
            yield return constructor;
        }

        const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        for (var baseType = type.BaseType; baseType is not null && baseType != typeof(object); baseType = baseType.BaseType)
        {
            foreach (var constructor in baseType.GetConstructors(AnyInstance)
                .Where(c => c.IsPublic || c.IsFamily || c.IsFamilyOrAssembly))
            {
                yield return constructor;
            }
        }
    }

    // An exact name wins; otherwise a camel-case parameter matches its Pascal-case property.
    private static PropertyInfo? FindProperty(PropertyInfo[] properties, string? name) =>
        Array.Find(properties, p => string.Equals(p.Name, name, StringComparison.Ordinal))
        ?? Array.Find(properties, p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
}
