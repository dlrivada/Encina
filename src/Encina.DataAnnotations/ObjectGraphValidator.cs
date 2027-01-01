using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Runtime.CompilerServices;
using Encina.Validation;
using AnnotationResult = System.ComponentModel.DataAnnotations.ValidationResult;

namespace Encina.DataAnnotations;

/// <summary>
/// Validates a request and every object reachable from it through its properties, collection
/// elements and dictionary values. One instance serves one validation call.
/// </summary>
internal sealed class ObjectGraphValidator
{
    /// <summary>
    /// The deepest level that is validated; the request is level 0 and each property value or
    /// collection element adds one. Same value as the default of MiniValidator.MaxDepth
    /// (MiniValidation 0.9.2, documented in its MiniValidation.xml).
    /// </summary>
    internal const int MaxDepth = 32;

    /// <summary>The most errors that are listed; one more entry says that the limit was reached.</summary>
    private const int MaxErrors = 100;

    private const string UnreadableMessage = "The value could not be read, so it was not validated.";

    private readonly IDictionary<object, object?> _items;
    private readonly HashSet<object> _visited = new(ReferenceEqualityComparer.Instance);
    private readonly List<ValidationError> _errors = [];

    // Set once a limit is reached: the result is already a failure, so the walk ends.
    private bool _stopped;

    public ObjectGraphValidator(IDictionary<object, object?> items) => _items = items;

    public IReadOnlyList<ValidationError> Validate(object request)
    {
        _visited.Add(request);
        Inspect(request, path: string.Empty, depth: 0);
        return _errors;
    }

    private void Visit(object? value, string path, int depth)
    {
        // Going on past a limit could take exponential time on getters that return a new
        // instance on every read.
        if (_stopped || value is null || IsLeaf(value.GetType()))
        {
            return;
        }

        if (depth > MaxDepth)
        {
            ReportDepth(path);
        }
        else if (_visited.Add(value))
        {
            Inspect(value, path, depth);
        }
    }

    private void Inspect(object value, string path, int depth)
    {
        // A pair, a union or a lazy value adds no path segment: its content is what is validated.
        if (WrappedContent.TryUnwrap(value, out var content))
        {
            Visit(content, path, depth + 1);
            return;
        }

        if (depth == 0 || IsInspectedAsObject(value.GetType()))
        {
            ValidateObject(value, path, depth);
        }

        if (ElementsOf(value) is { } elements)
        {
            VisitElements(elements, path, depth);
        }
    }

    // The items of a tuple are its elements; LanguageExt maps enumerate their entries as tuples.
    // Elements that cannot carry rules, such as the bytes of a file, are not enumerated.
    private static IEnumerable? ElementsOf(object value) => value switch
    {
        ITuple tuple => Enumerable.Range(0, tuple.Length).Select(i => tuple[i]),
        IEnumerable enumerable => HasLeafElements(value.GetType()) ? null : enumerable,
        _ => WrappedContent.ItemsOfMemory(value, IsLeafElement)
    };

    // Framework types are not inspected as objects. Neither are LanguageExt and Newtonsoft
    // collections: their properties return views of themselves. Their elements still are.
    private static bool IsInspectedAsObject(Type type) =>
        !IsFrameworkType(type)
        && !(RootNamespace(type) is "LanguageExt" or "Newtonsoft" && typeof(IEnumerable).IsAssignableFrom(type));

    private static bool HasLeafElements(Type type)
    {
        var elements = type.GetInterfaces()
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            .Select(i => i.GetGenericArguments()[0])
            .ToArray();

        return elements.Length > 0 && Array.TrueForAll(elements, IsLeafElement);
    }

    // Nullable is removed first, so that an optional pair is still seen as a pair.
    private static bool IsLeafElement(Type element) =>
        element == typeof(string)
        || (element.IsValueType && IsLeaf(Nullable.GetUnderlyingType(element) ?? element));

    private void ValidateObject(object instance, string path, int depth)
    {
        var shape = TypeShape.Of(instance.GetType());
        var values = ReadProperties(instance, shape, path);

        // Validator reads the visible properties itself, so attribute rules only run when all
        // of them can be read.
        if (Array.TrueForAll(shape.Visible, values.ContainsKey))
        {
            ValidateAttributes(instance, shape, values, path);
        }

        foreach (var (property, value) in values)
        {
            Visit(value, Combine(path, property.Name), depth + 1);
        }
    }

    private Dictionary<PropertyInfo, object?> ReadProperties(object instance, TypeShape shape, string path)
    {
        var values = new Dictionary<PropertyInfo, object?>(shape.Properties.Length);

        foreach (var property in shape.Properties)
        {
            if (TryRead(instance, property, out var value))
            {
                values[property] = value;
            }
            else
            {
                ReportUnreadable(Combine(path, property.Name));
            }
        }

        return values;
    }

    private void ValidateAttributes(
        object instance,
        TypeShape shape,
        Dictionary<PropertyInfo, object?> values,
        string path)
    {
        // These rules come first: IValidatableObject.Validate, which TryValidateObject calls,
        // must only run on an object whose attribute rules all pass.
        var failures = CheckUnseenRules(instance, shape, values);
        var results = new List<AnnotationResult>();

        // A hidden property that could not be read is already an error.
        if (failures.Count == 0 && values.Count == shape.Properties.Length)
        {
            ValidateWithValidator(instance, shape, values, results);
        }
        else
        {
            CheckDeclaredRules(instance, shape, values, results);
        }

        AddErrors(results, path, fallbackMember: null);

        foreach (var (member, result) in failures)
        {
            AddErrors([result], path, member);
        }
    }

    // When Validator throws, the rules are run one by one to find the one that cannot be
    // evaluated. If none of them fails, the exception is not from a rule and propagates.
    private void ValidateWithValidator(
        object instance,
        TypeShape shape,
        Dictionary<PropertyInfo, object?> values,
        List<AnnotationResult> results)
    {
        try
        {
            Validator.TryValidateObject(instance, CreateContext(instance), results, validateAllProperties: true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            results.Clear();
            CheckDeclaredRules(instance, shape, values, results);

            if (results.Count == 0)
            {
                throw;
            }
        }
    }

    // The rules that Validator does not see: those on constructor parameters, and those on
    // properties hidden by a property of the same name.
    private List<(string Member, AnnotationResult Result)> CheckUnseenRules(
        object instance,
        TypeShape shape,
        Dictionary<PropertyInfo, object?> values)
    {
        var failures = new List<(string, AnnotationResult)>();
        var declared = shape.Hidden.Select(property =>
            (Property: property, Attributes: property.GetCustomAttributes<ValidationAttribute>(inherit: true).ToArray()));

        foreach (var (property, attributes) in shape.ParameterRules.Concat(declared))
        {
            // A value that could not be read is already reported.
            if (!values.TryGetValue(property, out var value))
            {
                continue;
            }

            var context = CreateContext(instance);
            context.MemberName = property.Name;
            var results = new List<AnnotationResult>();
            Evaluate(() => Validator.TryValidateValue(value!, context, results, attributes), results, property.Name);
            failures.AddRange(results.Select(result => (property.Name, result)));
        }

        // Fail closed: a rule that would be left off a property is an error, not a silent gap.
        failures.AddRange(shape.SkippedByCase.Select(name => (name, new AnnotationResult(
            "The value could not be validated: property names differ only in case."))));

        return failures;
    }

    // Fail closed: a rule that cannot be evaluated on a value, for example one made for another
    // type, is an error. The exception message and the value are left out.
    private static void Evaluate(Func<bool> rule, List<AnnotationResult> results, params string[] members)
    {
        try
        {
            rule();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            results.Add(new AnnotationResult("The value could not be validated.", members));
        }
    }

    private static bool TryRead(object instance, PropertyInfo property, out object? value)
    {
        try
        {
            value = property.GetValue(instance);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Fail closed: the caller reports an error. The exception message is left out.
            value = null;
            return false;
        }
    }

    // The property and type attributes, in the order of Validator, without IValidatableObject.
    private void CheckDeclaredRules(
        object instance,
        TypeShape shape,
        Dictionary<PropertyInfo, object?> values,
        List<AnnotationResult> results)
    {
        // TryValidateProperty finds a property by its name, so only the visible ones are passed.
        foreach (var property in shape.Visible)
        {
            var context = CreateContext(instance);
            context.MemberName = property.Name;
            Evaluate(() => Validator.TryValidateProperty(values[property], context, results), results, property.Name);
        }

        if (results.Count == 0)
        {
            var typeRules = instance.GetType().GetCustomAttributes<ValidationAttribute>(inherit: true);
            Evaluate(() => Validator.TryValidateValue(instance, CreateContext(instance), results, typeRules), results);
        }
    }

    private void VisitElements(IEnumerable enumerable, string path, int depth)
    {
        var elements = ReadElements(enumerable, path);

        for (var index = 0; index < elements.Count && !_stopped; index++)
        {
            // The position identifies the element; a dictionary key is received data.
            Visit(elements[index], $"{path}[{index}]", depth + 1);
        }
    }

    // Only the enumeration is guarded: an exception thrown by a validation rule is not a read failure.
    private List<object?> ReadElements(IEnumerable enumerable, string path)
    {
        var elements = new List<object?>();

        try
        {
            foreach (var item in enumerable is IDictionary dictionary ? dictionary.Values : enumerable)
            {
                elements.Add(item);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ReportUnreadable(path);
        }

        return elements;
    }

    private ValidationContext CreateContext(object instance) => new(instance, serviceProvider: null, _items);

    private void AddErrors(List<AnnotationResult> results, string path, string? fallbackMember)
    {
        foreach (var result in results)
        {
            var member = result.MemberNames.FirstOrDefault() ?? fallbackMember;
            var propertyName = member is null ? NullIfEmpty(path) : Combine(path, member);
            AddError(new ValidationError(propertyName, result.ErrorMessage ?? "Validation error"));
        }
    }

    private void AddError(ValidationError error)
    {
        if (_errors.Count < MaxErrors)
        {
            _errors.Add(error);
        }
        else if (_errors.Count == MaxErrors)
        {
            _stopped = true;
            _errors.Add(new ValidationError(
                null,
                $"The limit of {MaxErrors} validation errors was reached; the rest is not listed."));
        }
    }

    private void ReportUnreadable(string path) =>
        AddError(new ValidationError(NullIfEmpty(path), UnreadableMessage));

    private void ReportDepth(string path)
    {
        _stopped = true;
        AddError(new ValidationError(path, $"The validation depth limit of {MaxDepth} levels was reached."));
    }

    private static bool IsLeaf(Type type) =>
        type.IsPrimitive
        || type.IsEnum
        || type == typeof(string)
        || (IsFrameworkType(type) && !HoldsValues(type));

    private static bool HoldsValues(Type type) =>
        typeof(IEnumerable).IsAssignableFrom(type)
        || typeof(ITuple).IsAssignableFrom(type)
        || WrappedContent.IsWrapper(type);

    private static bool IsFrameworkType(Type type)
    {
        if (type.IsArray)
        {
            return true;
        }

        return RootNamespace(type) is "System" or "Microsoft";
    }

    private static string? RootNamespace(Type type) => type.Namespace?.Split('.')[0];

    private static string Combine(string path, string member) => path.Length == 0 ? member : $"{path}.{member}";

    private static string? NullIfEmpty(string path) => path.Length == 0 ? null : path;
}
