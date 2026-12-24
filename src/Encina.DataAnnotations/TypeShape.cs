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
        Properties = FindProperties(type);

        // The properties come most derived first, so a name that was already seen is hidden.
        var names = new HashSet<string>(StringComparer.Ordinal);
        var visible = Properties.ToLookup(property => names.Add(property.Name));
        Visible = [.. visible[true]];
        Hidden = [.. visible[false]];
        ParameterRules = FindParameterRules(type, Properties);
        SkippedByCase = FindSkippedByCase(type, Properties);
    }

    /// <summary>
    /// Gets the names of properties that a constructor-parameter rule leaves out because another
    /// property, named the same except for case, is an exact match for the parameter.
    /// </summary>
    public string[] SkippedByCase { get; }

    /// <summary>
    /// Gets the public readable instance properties, without indexers, of the type and of its
    /// base types, most derived first. A property hidden by a <c>new</c> one is included; an
    /// overridden one is listed once.
    /// </summary>
    public PropertyInfo[] Properties { get; }

    /// <summary>Gets the properties that are reached by their name on the type.</summary>
    public PropertyInfo[] Visible { get; }

    /// <summary>Gets the properties hidden by a property of the same name.</summary>
    public PropertyInfo[] Hidden { get; }

    /// <summary>
    /// Gets the validation attributes declared on constructor parameters, keyed by each property
    /// of the same name. A positional record declares its attributes this way. The instance
    /// constructors of the type and of its base types are read, whatever their visibility.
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
            if (attributes.Length == 0)
            {
                continue;
            }

            foreach (var property in FindRuleProperties(parameter.Member.DeclaringType!, properties, parameter.Name))
            {
                rules.AddRange(attributes.Select(attribute => (property, attribute)));
            }
        }

        // A derived type may declare the same rule again on the parameter it passes down.
        return [.. rules
            .GroupBy(rule => rule.Property, rule => rule.Attribute)
            .Select(group => (group.Key, group.Distinct().ToArray()))];
    }

    private static string[] FindSkippedByCase(Type type, PropertyInfo[] properties) =>
        [.. Constructors(type)
            .SelectMany(c => c.GetParameters())
            .Where(p => p.IsDefined(typeof(ValidationAttribute), inherit: true))
            .Select(p => FindSkippedName(p.Member.DeclaringType!, properties, p.Name))
            .OfType<string>()
            .Distinct()];

    // The declaring type has the name only in another case, while the exact name, which the
    // rule follows, is that of a property the declaring type does not have.
    private static string? FindSkippedName(Type declaringType, PropertyInfo[] properties, string? name)
    {
        var own = FindProperties(declaringType);
        var skipped = !Array.Exists(own, p => string.Equals(p.Name, name, StringComparison.Ordinal))
            && Array.Exists(properties, p => string.Equals(p.Name, name, StringComparison.Ordinal));

        return skipped
            ? Array.Find(own, p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))?.Name
            : null;
    }

    // A rule applies to every property of that name between the type that declares the
    // constructor and the validated type, whatever the type of the property. When the declaring
    // type does not declare one itself, the one it inherits is among them.
    private static IEnumerable<PropertyInfo> FindRuleProperties(Type declaringType, PropertyInfo[] properties, string? name)
    {
        var named = FindNamed(properties, name);
        var below = named.Where(p => declaringType.IsAssignableFrom(p.DeclaringType)).ToArray();

        return Array.Exists(below, p => p.DeclaringType == declaringType)
            ? below
            : below.Concat(named.Except(below).Take(1));
    }

    // An exact name wins; otherwise a camel-case parameter matches its Pascal-case property.
    private static PropertyInfo[] FindNamed(PropertyInfo[] properties, string? name)
    {
        var exact = Array.FindAll(properties, p => string.Equals(p.Name, name, StringComparison.Ordinal));

        return exact.Length > 0
            ? exact
            : Array.FindAll(properties, p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    // DeclaredOnly on each level keeps the hidden properties. An override that only has a setter
    // is not readable, so the inherited property, whose getter it keeps, is the one listed.
    private static PropertyInfo[] FindProperties(Type type)
    {
        const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
        var found = new List<PropertyInfo>();

        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            foreach (var property in current.GetProperties(Declared).Where(IsReadable))
            {
                if (!found.Exists(kept => IsSameProperty(kept, property)))
                {
                    found.Add(property);
                }
            }
        }

        return [.. found];
    }

    // An override is the same property as the one it overrides.
    private static bool IsSameProperty(PropertyInfo left, PropertyInfo right)
    {
        var first = left.GetMethod!.GetBaseDefinition();
        var second = right.GetMethod!.GetBaseDefinition();

        return first.DeclaringType == second.DeclaringType && first.HasSameMetadataDefinitionAs(second);
    }

    private static IEnumerable<ConstructorInfo> Constructors(Type type)
    {
        const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            foreach (var constructor in current.GetConstructors(AnyInstance))
            {
                yield return constructor;
            }
        }
    }
}
