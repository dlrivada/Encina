using System.Collections;
using System.Reflection;
using LanguageExt;

namespace Encina.DataAnnotations;

/// <summary>
/// Types that only hold other values: pairs, lazy values, memory blocks and LanguageExt unions.
/// Their content is validated, not the wrapper itself.
/// </summary>
internal static class WrappedContent
{
    /// <summary>Whether the type holds one value or a block of values that must be validated.</summary>
    public static bool IsWrapper(Type type) => SingleValueProperty(type) is not null || IsMemory(type);

    /// <summary>
    /// Reads the single value of a pair, a LanguageExt union or a lazy value that already exists.
    /// A lazy value that was not created is left alone: creating it would run application code.
    /// </summary>
    public static bool TryUnwrap(object value, out object? content)
    {
        var type = value.GetType();
        var property = SingleValueProperty(type);
        var isPending = IsDefinition(type, typeof(Lazy<>)) && !IsCreated(value, type);
        content = isPending ? null : property?.GetValue(value);

        return property is not null;
    }

    /// <summary>Gets the items of a memory block, or <see langword="null"/> for any other value.</summary>
    public static IEnumerable? ItemsOfMemory(object value, Func<Type, bool> isLeafElement)
    {
        var type = value.GetType();

        return IsMemory(type) && !isLeafElement(type.GetGenericArguments()[0])
            ? (IEnumerable?)type.GetMethod(nameof(Memory<int>.ToArray))!.Invoke(value, null)
            : null;
    }

    // Value of a pair or a lazy value; Case of Option, Either (and their Unsafe forms) and Validation.
    private static PropertyInfo? SingleValueProperty(Type type)
    {
        if (type == typeof(DictionaryEntry)
            || IsDefinition(type, typeof(KeyValuePair<,>))
            || IsDefinition(type, typeof(Lazy<>)))
        {
            return type.GetProperty("Value");
        }

        return IsUnion(type) ? type.GetProperty("Case") : null;
    }

    private static bool IsUnion(Type type) =>
        typeof(IOptional).IsAssignableFrom(type)
        || typeof(IEither).IsAssignableFrom(type)
        || IsDefinition(type, typeof(LanguageExt.Validation<,>))
        || IsDefinition(type, typeof(LanguageExt.Validation<,,>));

    private static bool IsMemory(Type type) =>
        IsDefinition(type, typeof(Memory<>)) || IsDefinition(type, typeof(ReadOnlyMemory<>));

    private static bool IsCreated(object lazy, Type type) =>
        (bool)type.GetProperty(nameof(Lazy<int>.IsValueCreated))!.GetValue(lazy)!;

    private static bool IsDefinition(Type type, Type definition) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == definition;
}
