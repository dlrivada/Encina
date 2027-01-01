using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace Encina.Testing.Architecture;

/// <summary>
/// How the code of the scanned assemblies consumes one public option property, as found by
/// <see cref="OptionReaderRule.Analyze(IReadOnlyCollection{Type})"/>.
/// </summary>
public enum OptionPropertyReadKind
{
    /// <summary>
    /// A method outside the option type's own declaration and its validator calls the getter, or the
    /// value is copied into another option property that is itself read.
    /// </summary>
    Read,

    /// <summary>Only the option type's validator reads the property.</summary>
    ValidatorOnly,

    /// <summary>The value is only copied into other option properties, and none of them is read.</summary>
    CopyOnly,

    /// <summary>No method outside the option type's own declaration reads the property.</summary>
    Unread
}

/// <summary>
/// The read state of one public property of an option type (a class named <c>*Options</c>,
/// <c>*Settings</c> or <c>*Configuration</c>).
/// </summary>
public sealed class OptionPropertyReadResult
{
    internal OptionPropertyReadResult(
        string assemblyName, string typeName, string propertyName, OptionPropertyReadKind kind, IReadOnlyList<string> copiedInto)
    {
        AssemblyName = assemblyName;
        TypeName = typeName;
        PropertyName = propertyName;
        Kind = kind;
        CopiedInto = copiedInto;
    }

    /// <summary>
    /// Gets the identifiers of the option properties this property's value is copied into, ordered; empty when it is never copied.
    /// </summary>
    public IReadOnlyList<string> CopiedInto { get; }

    /// <summary>Gets the simple name of the assembly that declares the option type.</summary>
    public string AssemblyName { get; }

    /// <summary>Gets the full name of the option type that declares the property.</summary>
    public string TypeName { get; }

    /// <summary>Gets the name of the property.</summary>
    public string PropertyName { get; }

    /// <summary>Gets how the property is consumed.</summary>
    public OptionPropertyReadKind Kind { get; }

    /// <summary>Gets a value indicating whether the property counts as unread (any kind but <see cref="OptionPropertyReadKind.Read"/>).</summary>
    public bool IsUnread => Kind != OptionPropertyReadKind.Read;

    /// <summary>Gets the stable identifier used in the baseline: <c>Assembly::Namespace.Type.Property</c>.</summary>
    public string Id => $"{AssemblyName}::{TypeName}.{PropertyName}";

    /// <inheritdoc />
    public override string ToString() => $"{Id} ({Kind})";
}

/// <summary>
/// Architecture rule of #3480: every public property of an option type has a reader outside its own
/// declaration and its own validator.
/// </summary>
/// <remarks>
/// <para>
/// The readers are found in IL, not by name: a property is read when a method of a scanned type calls
/// its getter (directly, through an interface it implements or through the virtual member it overrides)
/// or takes its getter's token (an expression tree). A call is not a read when it comes from:
/// </para>
/// <list type="bullet">
/// <item><description>the option type itself, a type nested in it or a type derived from it (its own declaration), unless
/// code outside the type calls the member that reads it (<c>Describe() =&gt; Name</c>), directly or through other members of the
/// type; <c>ToString</c>, <c>Equals</c>, <c>GetHashCode</c>, constructors and <c>Validate*</c> members do not count;</description></item>
/// <item><description>its validator: an <c>IValidateOptions&lt;T&gt;</c> of the type, a type named <c>{Type}Validator</c>, or a <c>*Validator</c> whose base or interface takes the type as a generic argument;</description></item>
/// <item><description>a pure copy, where the getter's value goes straight into the setter of another option property: the
/// source counts as read only when the destination is read.</description></item>
/// </list>
/// <para>
/// <c>IConfiguration.Bind</c> and the options binder only set properties through reflection, so a property that is
/// bound and never read by code stays unread: the host can set it and nothing happens.
/// </para>
/// <para>
/// The analyzed properties are the public instance properties with a public getter, declared by a public class whose
/// name ends with <c>Options</c>, <c>Settings</c> or <c>Configuration</c>. Indexers, static properties and computed
/// get-only value or string properties (no setter and no compiler-generated backing field) are skipped, because a host
/// cannot set them; a get-only collection view stays, because the host fills it through the type's methods.
/// </para>
/// </remarks>
public static class OptionReaderRule
{
    private const BindingFlags AllDeclared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private const string ValidateOptionsInterface = "Microsoft.Extensions.Options.IValidateOptions`1";

    private static readonly string[] OptionSuffixes = ["Options", "Settings", "Configuration"];

    private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(static field => (OpCode)field.GetValue(null)!)
        .ToDictionary(static code => code.Value);

    /// <summary>
    /// Returns whether a type name (with or without a generic arity suffix) names an option type:
    /// it ends with <c>Options</c>, <c>Settings</c> or <c>Configuration</c>.
    /// </summary>
    /// <param name="typeName">The simple type name, for example <c>NatsOptions</c> or <c>CacheOptions`1</c>.</param>
    /// <returns><see langword="true"/> when the name ends with one of the option suffixes.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="typeName"/> is null.</exception>
    public static bool IsOptionTypeName(string typeName)
    {
        ArgumentNullException.ThrowIfNull(typeName);

        var name = StripArity(typeName);
        return OptionSuffixes.Any(suffix => name.EndsWith(suffix, StringComparison.Ordinal));
    }

    /// <summary>
    /// Analyzes every public option property declared in the given assemblies against the readers in the same assemblies.
    /// </summary>
    /// <param name="assemblies">The assemblies that declare the option types and hold their readers.</param>
    /// <returns>One result per public instance property of a public option type, ordered by <see cref="OptionPropertyReadResult.Id"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="assemblies"/> is null.</exception>
    public static IReadOnlyList<OptionPropertyReadResult> Analyze(IReadOnlyList<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        return Analyze(assemblies.SelectMany(LoadableTypes).ToList());
    }

    /// <summary>
    /// Analyzes every public option property declared by the given types (and the types nested in them) against
    /// the readers among the same types.
    /// </summary>
    /// <param name="types">The types that declare the option types and hold their readers; nested types are included.</param>
    /// <returns>One result per public instance property of a public option type, ordered by <see cref="OptionPropertyReadResult.Id"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="types"/> is null.</exception>
    public static IReadOnlyList<OptionPropertyReadResult> Analyze(IReadOnlyCollection<Type> types)
    {
        ArgumentNullException.ThrowIfNull(types);

        var scope = new HashSet<Type>();
        foreach (var type in types)
        {
            AddWithNested(type, scope);
        }

        var scan = new Scan(scope.Where(IsOptionType));
        foreach (var method in scope.SelectMany(DeclaredMethods))
        {
            scan.Visit(method);
        }

        return scan.Results();
    }

    /// <summary>
    /// Compares the current unread properties with the committed baseline under a strict ratchet: a property that is
    /// unread and not in the baseline fails, and a baseline entry that is no longer unread fails until it is removed.
    /// </summary>
    /// <param name="unreadIds">The <see cref="OptionPropertyReadResult.Id"/> of every property that counts as unread now.</param>
    /// <param name="baselineIds">The identifiers listed in the committed baseline.</param>
    /// <returns>One message per violation, empty when the baseline matches exactly.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="unreadIds"/> or <paramref name="baselineIds"/> is null.</exception>
    public static IReadOnlyList<string> CompareWithBaseline(IEnumerable<string> unreadIds, IEnumerable<string> baselineIds)
    {
        ArgumentNullException.ThrowIfNull(unreadIds);
        ArgumentNullException.ThrowIfNull(baselineIds);

        var unread = unreadIds.ToHashSet(StringComparer.Ordinal);
        var baseline = baselineIds.ToList();
        var listed = baseline.ToHashSet(StringComparer.Ordinal);

        var added = unread.Where(id => !listed.Contains(id))
            .Select(id => $"New unread option property '{id}': read it where it takes effect or delete it; the baseline only shrinks.");
        var fixedOnes = listed.Where(id => !unread.Contains(id))
            .Select(id => $"'{id}' is in the baseline but is no longer unread: remove it from the baseline in the same change.");
        var duplicates = baseline.GroupBy(id => id, StringComparer.Ordinal).Where(group => group.Count() > 1)
            .Select(group => $"'{group.Key}' is listed {group.Count()} times in the baseline.");

        return added.Concat(fixedOnes).Concat(duplicates).Order(StringComparer.Ordinal).ToList();
    }

    private static bool IsOptionType(Type type) =>
        type is { IsClass: true, IsVisible: true }
        && !type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)
        && IsOptionTypeName(type.Name);

    private static string StripArity(string name)
    {
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        return tick < 0 ? name : name[..tick];
    }

    private static void AddWithNested(Type type, HashSet<Type> scope)
    {
        if (!scope.Add(type))
        {
            return;
        }

        foreach (var nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
        {
            AddWithNested(nested, scope);
        }
    }

    private static IEnumerable<MethodBase> DeclaredMethods(Type type) =>
        type.GetMethods(AllDeclared).Cast<MethodBase>().Concat(type.GetConstructors(AllDeclared));

    private static IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
    }

    private static MemberKey KeyOf(MemberInfo member) => new(member.Module, member.MetadataToken);

    private readonly record struct MemberKey(Module Module, int Token);

    private readonly record struct Instruction(OpCode Code, int Token);

    private enum CallerRole
    {
        Other,
        Self,
        Validator
    }

    private sealed class Candidate(PropertyInfo property)
    {
        public PropertyInfo Property { get; } = property;

        public Type OptionType { get; } = property.DeclaringType!;

        public bool DirectRead { get; set; }

        public bool ValidatorRead { get; set; }

        public HashSet<Candidate> CopyTargets { get; } = [];
    }

    private sealed class Scan
    {
        private static readonly Type[] ResolutionFailures =
            [typeof(ArgumentException), typeof(TypeLoadException), typeof(FileNotFoundException), typeof(MissingMemberException), typeof(BadImageFormatException)];

        private static readonly HashSet<string> NotEntryPoints =
            new(["ToString", "Equals", "GetHashCode", "PrintMembers", "<Clone>$"], StringComparer.Ordinal);

        private readonly List<Candidate> _candidates = [];
        private readonly HashSet<Type> _optionTypes = [];
        private readonly Dictionary<MemberKey, List<Candidate>> _getters = [];
        private readonly Dictionary<MemberKey, Candidate> _setters = [];
        private readonly Dictionary<MemberKey, Candidate> _viewFields = [];
        private readonly Dictionary<MemberKey, HashSet<Candidate>> _selfReads = [];
        private readonly Dictionary<MemberKey, HashSet<MemberKey>> _selfCalls = [];
        private readonly HashSet<MemberKey> _entryPoints = [];
        private readonly Dictionary<(Type Caller, Type Option), CallerRole> _roles = [];

        public Scan(IEnumerable<Type> optionTypes)
        {
            foreach (var type in optionTypes)
            {
                Register(type);
            }
        }

        // A read inside the option type's own members (Describe() => Name) counts when code outside the type calls
        // that member, directly or through other members of the type: _selfReads, _selfCalls and _entryPoints hold it.
        public void Visit(MethodBase method)
        {
            var caller = KeyOf(method);
            AddStateMachine(method, caller);
            var instructions = Decode(method);
            for (var index = 0; index < instructions.Count; index++)
            {
                var next = index + 1 < instructions.Count ? instructions[index + 1] : (Instruction?)null;
                switch (ResolveMember(method, instructions[index]))
                {
                    case MethodBase called:
                        VisitCall(method, caller, called, next);
                        break;
                    case FieldInfo field when _viewFields.TryGetValue(KeyOf(field), out var view):
                        RecordRead(method, caller, view, copyTarget: null);
                        break;
                }
            }
        }

        public List<OptionPropertyReadResult> Results()
        {
            MarkMemberReads();
            var read = ReadSet();
            return _candidates
                .Select(candidate => new OptionPropertyReadResult(
                    AssemblyNameOf(candidate),
                    TypeNameOf(candidate),
                    candidate.Property.Name,
                    KindOf(candidate, read.Contains(candidate)),
                    candidate.CopyTargets.Select(IdOf).Order(StringComparer.Ordinal).ToList()))
                .OrderBy(static result => result.Id, StringComparer.Ordinal)
                .ToList();
        }

        private void MarkMemberReads()
        {
            foreach (var reads in Reachable().Select(key => _selfReads.GetValueOrDefault(key)).OfType<HashSet<Candidate>>())
            {
                reads.ToList().ForEach(static candidate => candidate.DirectRead = true);
            }
        }

        // A copy source is read when its destination is read, through any chain of copies.
        private HashSet<Candidate> ReadSet()
        {
            var read = _candidates.Where(static candidate => candidate.DirectRead).ToHashSet();
            while (_candidates.Where(candidate => !read.Contains(candidate) && candidate.CopyTargets.Overlaps(read)).ToList() is { Count: > 0 } reached)
            {
                read.UnionWith(reached);
            }

            return read;
        }

        private static string AssemblyNameOf(Candidate candidate) => candidate.OptionType.Assembly.GetName().Name ?? string.Empty;

        private static string TypeNameOf(Candidate candidate) => candidate.OptionType.FullName ?? candidate.OptionType.Name;

        private static string IdOf(Candidate candidate) => $"{AssemblyNameOf(candidate)}::{TypeNameOf(candidate)}.{candidate.Property.Name}";

        private static OptionPropertyReadKind KindOf(Candidate candidate, bool read) => read
            ? OptionPropertyReadKind.Read
            : candidate.ValidatorRead
                ? OptionPropertyReadKind.ValidatorOnly
                : candidate.CopyTargets.Count > 0 ? OptionPropertyReadKind.CopyOnly : OptionPropertyReadKind.Unread;

        private static void AddTo<TValue>(Dictionary<MemberKey, HashSet<TValue>> map, MemberKey key, TValue value)
        {
            if (!map.TryGetValue(key, out var set))
            {
                map[key] = set = [];
            }

            set.Add(value);
        }

        private static bool IsEntryPoint(MethodBase method) =>
            !method.IsConstructor
            && !NotEntryPoints.Contains(method.Name)
            && !method.Name.StartsWith("Validate", StringComparison.Ordinal);

        private HashSet<MemberKey> Reachable()
        {
            var reached = new HashSet<MemberKey>(_entryPoints);
            var pending = new Queue<MemberKey>(_entryPoints);
            while (pending.TryDequeue(out var current))
            {
                foreach (var callee in _selfCalls.GetValueOrDefault(current) ?? [])
                {
                    if (reached.Add(callee))
                    {
                        pending.Enqueue(callee);
                    }
                }
            }

            return reached;
        }

        private void VisitCall(MethodBase method, MemberKey caller, MethodBase called, Instruction? next)
        {
            var key = KeyOf(called);
            if (_getters.TryGetValue(key, out var targets))
            {
                var copyTarget = next is { } following ? ResolveSetter(method, following) : null;
                targets.ForEach(candidate => RecordRead(method, caller, candidate, copyTarget));
            }

            if (OwnerOf(called.DeclaringType) is { } owner && IsEntryPoint(called))
            {
                RecordCall(method, caller, owner, key);
            }
        }

        private void RecordRead(MethodBase method, MemberKey caller, Candidate candidate, Candidate? copyTarget)
        {
            var role = RoleOf(method.DeclaringType!, candidate.OptionType);
            if (role == CallerRole.Self)
            {
                AddTo(_selfReads, caller, candidate);
                return;
            }

            Record(candidate, role, copyTarget);
        }

        private void RecordCall(MethodBase method, MemberKey caller, Type owner, MemberKey callee)
        {
            var role = RoleOf(method.DeclaringType!, owner);
            if (role == CallerRole.Self)
            {
                AddTo(_selfCalls, caller, callee);
            }
            else if (role == CallerRole.Other)
            {
                _entryPoints.Add(callee);
            }
        }

        // An async or iterator member runs its body in a compiler-generated MoveNext that no IL calls directly.
        private void AddStateMachine(MethodBase method, MemberKey caller)
        {
            if (method.GetCustomAttribute<StateMachineAttribute>(inherit: false)?.StateMachineType.GetMethod("MoveNext", AllDeclared) is { } moveNext)
            {
                AddTo(_selfCalls, caller, KeyOf(moveNext));
            }
        }

        private Type? OwnerOf(Type? type)
        {
            for (; type is not null; type = type.DeclaringType)
            {
                var definition = type.IsConstructedGenericType ? type.GetGenericTypeDefinition() : type;
                if (_optionTypes.Contains(definition))
                {
                    return definition;
                }
            }

            return null;
        }

        private static void Record(Candidate candidate, CallerRole role, Candidate? copyTarget)
        {
            if (role == CallerRole.Validator)
            {
                candidate.ValidatorRead = true;
            }
            else if (role == CallerRole.Other && copyTarget is not null)
            {
                candidate.CopyTargets.Add(copyTarget);
            }
            else if (role == CallerRole.Other)
            {
                candidate.DirectRead = true;
            }
        }

        private static bool IsValidatorOf(Type type, Type option)
        {
            var name = StripArity(type.Name);
            return name == StripArity(option.Name) + "Validator"
                || type.GetInterfaces().Any(contract => IsValidateOptionsOf(contract, option))
                || (name.EndsWith("Validator", StringComparison.Ordinal) && BaseTypes(type).Any(baseType => TakesOption(baseType, option)));
        }

        private static bool IsValidateOptionsOf(Type contract, Type option) =>
            contract.IsGenericType
            && contract.GetGenericTypeDefinition().FullName == ValidateOptionsInterface
            && TakesOption(contract, option);

        private static bool TakesOption(Type type, Type option) =>
            type.IsGenericType && type.GetGenericArguments().Any(argument => !argument.IsGenericParameter && option.IsAssignableFrom(argument));

        private static IEnumerable<Type> BaseTypes(Type type)
        {
            for (var current = type.BaseType; current is not null; current = current.BaseType)
            {
                yield return current;
            }
        }

        private static List<Instruction> Decode(MethodBase method)
        {
            var instructions = new List<Instruction>();
            if (ReadIl(method) is not { } il)
            {
                return instructions;
            }

            for (var position = 0; position < il.Length;)
            {
                var code = ReadOpCode(il, ref position);
                var token = IsMemberOperand(code) ? BitConverter.ToInt32(il, position) : 0;
                instructions.Add(new Instruction(code, token));
                position += OperandSize(code, il, position);
            }

            return instructions;
        }

        private static byte[]? ReadIl(MethodBase method)
        {
            try
            {
                return method.GetMethodBody()?.GetILAsByteArray();
            }
            catch (Exception ex) when (ex is BadImageFormatException or InvalidOperationException or TypeLoadException or FileNotFoundException)
            {
                return null;
            }
        }

        private static OpCode ReadOpCode(byte[] il, ref int position)
        {
            short value = il[position++];
            if (value == 0xFE)
            {
                value = unchecked((short)(0xFE00 | il[position++]));
            }

            return OpCodesByValue[value];
        }

        // crap-exempt: single-question switch — the operand size of each IL operand type.
        private static int OperandSize(OpCode code, byte[] il, int position) => code.OperandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
            OperandType.InlineVar => 2,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(il, position)),
            _ => 4
        };

        private static bool IsMemberOperand(OpCode code) =>
            code.OperandType is OperandType.InlineMethod or OperandType.InlineTok or OperandType.InlineField;

        private static MemberInfo? ResolveMember(MethodBase context, Instruction instruction) =>
            IsMemberOperand(instruction.Code) ? ResolveToken(context, instruction.Token) : null;

        private static MemberInfo? ResolveToken(MethodBase context, int token)
        {
            try
            {
                return context.Module.ResolveMember(token, TypeArgumentsOf(context), MethodArgumentsOf(context));
            }
            catch (Exception ex) when (IsResolutionFailure(ex))
            {
                // A reference into an assembly the test host cannot load: it cannot be an option getter of the scope.
                return null;
            }
        }

        private static Type[]? TypeArgumentsOf(MethodBase method) =>
            method.DeclaringType is { IsGenericType: true } type ? type.GetGenericArguments() : null;

        private static Type[]? MethodArgumentsOf(MethodBase method) =>
            method is MethodInfo { IsGenericMethod: true } ? method.GetGenericArguments() : null;

        private static bool IsResolutionFailure(Exception ex) => ResolutionFailures.Any(type => type.IsInstanceOfType(ex));

        private static bool IsAnalyzed(PropertyInfo property) =>
            property.GetMethod is { IsPublic: true } && property.GetIndexParameters().Length == 0 && !IsComputed(property);

        private void Register(Type type)
        {
            _optionTypes.Add(type);
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(IsAnalyzed))
            {
                AddCandidate(property);
            }

            AddInterfaceGetters(type);
        }

        private void AddCandidate(PropertyInfo property)
        {
            var getter = property.GetMethod!;
            var candidate = new Candidate(property);
            _candidates.Add(candidate);
            AddGetter(KeyOf(getter), candidate);
            AddGetter(KeyOf(getter.GetBaseDefinition()), candidate);
            if (property.SetMethod is { } setter)
            {
                _setters[KeyOf(setter)] = candidate;
            }
            else if (ViewFieldOf(getter) is { } field)
            {
                _viewFields[KeyOf(field)] = candidate;
            }
        }

        // A get-only view (Items => _items) is read wherever a member of its type reads the field it returns.
        private static FieldInfo? ViewFieldOf(MethodInfo getter)
        {
            var fields = Decode(getter).Where(static instruction => instruction.Code == OpCodes.Ldfld)
                .Select(instruction => ResolveToken(getter, instruction.Token)).OfType<FieldInfo>().ToList();
            return fields.Count == 1 ? fields[0] : null;
        }

        private void AddInterfaceGetters(Type type)
        {
            var byGetter = _candidates.Where(candidate => candidate.OptionType == type)
                .ToDictionary(candidate => KeyOf(candidate.Property.GetMethod!));
            foreach (var contract in type.GetInterfaces())
            {
                AddInterfaceMap(InterfaceMapOf(type, contract), byGetter);
            }
        }

        private void AddInterfaceMap(InterfaceMapping? mapping, Dictionary<MemberKey, Candidate> byGetter)
        {
            if (mapping is not { } map)
            {
                return;
            }

            for (var index = 0; index < map.TargetMethods.Length; index++)
            {
                if (byGetter.TryGetValue(KeyOf(map.TargetMethods[index]), out var candidate))
                {
                    AddGetter(KeyOf(map.InterfaceMethods[index]), candidate);
                }
            }
        }

        // A get-only value or string property without a compiler-generated backing field is computed from other state
        // (IsEnabled => X > 0): a host cannot set it. A get-only reference-type view (a collection filled by a method) stays.
        private static bool IsComputed(PropertyInfo property) =>
            property.SetMethod is null
            && (property.PropertyType.IsValueType || property.PropertyType == typeof(string))
            && property.DeclaringType!.GetField($"<{property.Name}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic) is null;

        private static InterfaceMapping? InterfaceMapOf(Type type, Type contract)
        {
            try
            {
                return type.GetInterfaceMap(contract);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException)
            {
                return null;
            }
        }

        private void AddGetter(MemberKey key, Candidate candidate)
        {
            if (!_getters.TryGetValue(key, out var list))
            {
                _getters[key] = list = [];
            }

            if (!list.Contains(candidate))
            {
                list.Add(candidate);
            }
        }

        private Candidate? ResolveSetter(MethodBase context, Instruction instruction) =>
            instruction.Code.OperandType == OperandType.InlineMethod
            && ResolveMember(context, instruction) is MethodBase called
            && _setters.TryGetValue(KeyOf(called), out var target)
                ? target
                : null;

        private CallerRole RoleOf(Type caller, Type option)
        {
            if (_roles.TryGetValue((caller, option), out var cached))
            {
                return cached;
            }

            var role = CallerRole.Other;
            for (var type = caller; type is not null && role == CallerRole.Other; type = type.DeclaringType)
            {
                role = option.IsAssignableFrom(type) ? CallerRole.Self
                    : IsValidatorOf(type, option) ? CallerRole.Validator
                    : CallerRole.Other;
            }

            return _roles[(caller, option)] = role;
        }
    }
}
