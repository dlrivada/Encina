using System.Reflection;
using System.Text.Json.Serialization.Metadata;

using Encina.Compliance.DataSubjectRights;
using Encina.Marten.GDPR.Abstractions;
using Encina.Marten.GDPR.Diagnostics;

using Marten;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Marten.GDPR;

/// <summary>
/// Validates crypto-shredding at startup and stops the host when anything would store personal data in plaintext,
/// make it unreadable, or keep it out of erasure.
/// </summary>
/// <remarks>
/// <para>
/// In order: the store serializer is a <see cref="CryptoShredderSerializer"/>; the contract modifier is still
/// installed (resolver identity and chain, nested canary); the infrastructure is safe (the async daemon does not
/// skip serialization errors, the erasure router and the Marten locator are not bypassed); then every type of the
/// scanned assemblies that declares or reaches a <c>[CryptoShredded]</c> property is classified through its
/// System.Text.Json contract, following the contract graph (property, element, key and derived types) so closed
/// generics and types of other assemblies are checked too.
/// </para>
/// <para>
/// Every issue is reported once, on its declaring type, with its reasons (event 8459), and one
/// <see cref="CryptoShreddingConfigurationException"/> lists them all (event 8470). Open generic types get the
/// reflection rules only; their subject-id type check is deferred to the closed types (event 8473).
/// </para>
/// </remarks>
internal sealed class CryptoShreddingStartupValidationHostedService : IHostedLifecycleService
{
    private readonly CryptoShreddingValidationDescriptor _descriptor;
    private readonly IServiceProvider _services;
    private readonly CryptoShreddingOptions _options;
    private readonly ILogger<CryptoShreddingStartupValidationHostedService> _logger;

    public CryptoShreddingStartupValidationHostedService(
        CryptoShreddingValidationDescriptor descriptor,
        IServiceProvider services,
        IOptions<CryptoShreddingOptions> options,
        ILogger<CryptoShreddingStartupValidationHostedService> logger)
    {
        _descriptor = descriptor;
        _services = services;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Validates before any hosted service starts (<see cref="IHostedLifecycleService.StartingAsync"/> runs before every
    /// <c>StartAsync</c>), so a misconfiguration stops the host before Marten's async daemon processes an event.
    /// </summary>
    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        // Before the ValidateOnStartup exit: the opt-out of the scan never opts out of the key store rule (ADR-050).
        await CheckKeyStoreAsync().ConfigureAwait(false);

        if (!_options.ValidateOnStartup)
        {
            _logger.StartupValidationSkipped();
            return;
        }

        var store = _services.GetRequiredService<IDocumentStore>();
        var serializer = RequireWrappedSerializer(store);
        serializer.VerifyContractModifierInstalled();
        await CheckInfrastructureAsync(store).ConfigureAwait(false);

        var typeCount = ValidateTypes(serializer);
        _logger.StartupValidationCompleted(typeCount);
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private CryptoShredderSerializer RequireWrappedSerializer(IDocumentStore store)
    {
        var serializer = store.Options.Serializer();
        return serializer as CryptoShredderSerializer
            ?? throw Infrastructure(CryptoShreddingConfigurationProblem.SerializerNotWrapped, serializer.GetType());
    }

    // -- Infrastructure --------------------------------------------------------------------------------------------

    private async Task CheckInfrastructureAsync(IDocumentStore store)
    {
        if (store.Options is StoreOptions { Projections.Errors.SkipSerializationErrors: true })
        {
            throw Infrastructure(CryptoShreddingConfigurationProblem.ProjectionSkipsSerializationErrors, typeof(StoreOptions));
        }

        // Async disposal: a scoped service may implement only IAsyncDisposable.
        await using var scope = _services.CreateAsyncScope();
        CheckErasureStrategy(scope.ServiceProvider);
        CheckLocator(scope.ServiceProvider);
    }

    private void CheckErasureStrategy(IServiceProvider scoped)
    {
        var strategy = scoped.GetService<IDataErasureStrategy>();
        if (strategy is not CryptoShredRoutingErasureStrategy)
        {
            throw Infrastructure(CryptoShreddingConfigurationProblem.ErasureStrategyBypassed, strategy?.GetType() ?? typeof(IDataErasureStrategy));
        }
    }

    // Last registration wins, so with several locators the resolved one must aggregate all the others; otherwise
    // the shadowed locators are silently left out of access and erasure (fail closed).
    private void CheckLocator(IServiceProvider scoped)
    {
        var registered = scoped.GetServices<IPersonalDataLocator>().ToList();
        if (registered.Count <= 1)
        {
            return;
        }

        var missing = MissingLocatorTypes(scoped.GetService<IPersonalDataLocator>(), registered);
        if (missing.Count > 0)
        {
            throw Infrastructure(
                CryptoShreddingConfigurationProblem.PersonalDataLocatorBypassed,
                string.Join(", ", missing.Select(type => type.FullName ?? type.Name)));
        }
    }

    /// <summary>
    /// Returns the registered locator types (composites aside) that the resolved locator does not reach, directly
    /// or through nested composites.
    /// </summary>
    internal static IReadOnlyList<Type> MissingLocatorTypes(IPersonalDataLocator? resolved, IEnumerable<IPersonalDataLocator> registered)
    {
        var reachable = new HashSet<Type>();
        CollectReachable(resolved, reachable);
        return [.. registered
            .Select(locator => locator.GetType())
            .Where(type => type != typeof(CompositePersonalDataLocator) && !reachable.Contains(type))
            .Distinct()];
    }

    private static void CollectReachable(IPersonalDataLocator? locator, HashSet<Type> reachable)
    {
        if (locator is null)
        {
            return;
        }

        reachable.Add(locator.GetType());
        if (locator is CompositePersonalDataLocator composite)
        {
            foreach (var inner in composite.Locators)
            {
                CollectReachable(inner, reachable);
            }
        }
    }

    // The in-memory store loses every key on restart, so outside Development (or with no known environment) the
    // host does not start. Fail closed, no switch (ADR-050, #1191).
    private async Task CheckKeyStoreAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        if (scope.ServiceProvider.GetService<ISubjectKeyProvider>() is not InMemorySubjectKeyProvider)
        {
            return;
        }

        if (_services.GetService<IHostEnvironment>() is { } environment && environment.IsDevelopment())
        {
            _logger.InMemoryKeyStoreInUse();
            return;
        }

        throw Infrastructure(
            CryptoShreddingConfigurationProblem.InMemoryKeyStoreOutsideDevelopment,
            typeof(InMemorySubjectKeyProvider));
    }

    private CryptoShreddingConfigurationException Infrastructure(CryptoShreddingConfigurationProblem problem, Type component) =>
        Infrastructure(problem, component.FullName ?? component.Name);

    private CryptoShreddingConfigurationException Infrastructure(CryptoShreddingConfigurationProblem problem, string componentName)
    {
        _logger.CryptoShreddingInfrastructureInvalid(problem.ToString(), componentName);
        return new CryptoShreddingConfigurationException(problem, [], componentName);
    }

    // -- Types -----------------------------------------------------------------------------------------------------

    private int ValidateTypes(CryptoShredderSerializer serializer)
    {
        var scan = new ScanState();
        foreach (var type in _descriptor.Assemblies.SelectMany(LoadTypes).Where(IsCandidate))
        {
            ValidateCandidate(serializer, type, scan);
        }

        if (scan.Unseen.Count > 0)
        {
            throw Infrastructure(CryptoShreddingConfigurationProblem.ContractModifierMissing, scan.Unseen[0]);
        }

        ThrowIfIssues(scan);
        return scan.OwnerTypes.Count;
    }

    private void ValidateCandidate(CryptoShredderSerializer serializer, Type type, ScanState scan)
    {
        var shape = CryptoShreddedPropertyClassifier.GetShape(type);
        if (shape.IsOwner)
        {
            scan.OwnerTypes.Add(type);
            WarnPersonalDataSubjectIds(shape, scan);
        }

        if (type.ContainsGenericParameters)
        {
            scan.AddIssues(shape.Issues);
            foreach (var property in shape.DeferredChecks)
            {
                _logger.OpenGenericCheckDeferred(CryptoShreddedPropertyClassifier.TypeName(type), property);
            }

            return;
        }

        WalkContracts(serializer, type, scan);
    }

    /// <summary>Resolves the contract of a closed type and of every crypto-relevant type its contract reaches.</summary>
    private static void WalkContracts(CryptoShredderSerializer serializer, Type root, ScanState scan)
    {
        var pending = new Queue<Type>([root]);
        while (pending.Count > 0)
        {
            var type = pending.Dequeue();
            if (!scan.Visited.Add(type) || ResolveOrCollect(serializer, type, scan) is not { } typeInfo)
            {
                continue;
            }

            foreach (var next in ContractNeighbours(typeInfo).Where(IsCryptoRelevant))
            {
                pending.Enqueue(next);
            }
        }
    }

    private static JsonTypeInfo? ResolveOrCollect(CryptoShredderSerializer serializer, Type type, ScanState scan)
    {
        try
        {
            var typeInfo = serializer.ResolveContract(type, out var modifierSawType);
            if (!modifierSawType)
            {
                scan.Unseen.Add(type);
            }

            return typeInfo;
        }
        catch (CryptoShreddingConfigurationException ex)
        {
            scan.AddIssues(ex.Issues);
            return null;
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException)
        {
            // A type System.Text.Json cannot handle at all is never written, so it cannot leak.
            return null;
        }
    }

    private static IEnumerable<Type> ContractNeighbours(JsonTypeInfo typeInfo) =>
        typeInfo.Properties.Select(property => property.PropertyType)
            .Concat(new[] { typeInfo.ElementType, typeInfo.KeyType }.OfType<Type>())
            .Concat(DerivedTypes(typeInfo));

    private static IEnumerable<Type> DerivedTypes(JsonTypeInfo typeInfo) =>
        typeInfo.PolymorphismOptions is { } polymorphism ? polymorphism.DerivedTypes.Select(d => d.DerivedType) : [];

    private static bool IsCryptoRelevant(Type type) =>
        CryptoShreddedPropertyClassifier.GetShape(type).IsRelevant || CryptoShreddedPropertyClassifier.ReachesCryptoOwner(type);

    private static bool IsCandidate(Type type) =>
        !CryptoShreddedPropertyClassifier.IsTerminal(type)
        && !(type.IsAbstract && type.IsSealed)
        && !typeof(Delegate).IsAssignableFrom(type)
        && IsCryptoRelevant(type);

    private void WarnPersonalDataSubjectIds(CryptoShreddedTypeShape shape, ScanState scan)
    {
        foreach (var subjectId in shape.Members.Select(m => m.SubjectIdProperty).OfType<PropertyInfo>())
        {
            if (CryptoShreddedPropertyClassifier.PersonalDataOf(subjectId) is not null
                && scan.WarnedSubjectIds.Add((subjectId.DeclaringType!, subjectId.Name)))
            {
                _logger.SubjectIdPropertyIsPersonalData(CryptoShreddedPropertyClassifier.TypeName(subjectId.DeclaringType!), subjectId.Name);
            }
        }
    }

    private void ThrowIfIssues(ScanState scan)
    {
        if (scan.Issues.Count == 0)
        {
            return;
        }

        var issues = scan.Issues
            .Select(entry => new CryptoShreddedPropertyIssue(entry.Key.Type, entry.Key.Property, entry.Value))
            .ToList();
        foreach (var issue in issues)
        {
            _logger.AttributeMisconfigured(issue.DeclaringTypeName, issue.PropertyName, issue.Problems.ToString());
        }

        _logger.StartupValidationFailed(issues.Count, issues.Select(i => i.DeclaringTypeName).Distinct(StringComparer.Ordinal).Count());
        throw new CryptoShreddingConfigurationException(CryptoShreddingConfigurationProblem.MisconfiguredProperties, issues);
    }

    private Type[] LoadTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            _logger.StartupTypeLoadPartial(assembly.GetName().Name ?? "unknown", ex.LoaderExceptions.Length);
            return [.. ex.Types.OfType<Type>()];
        }
    }

    /// <summary>The state of one startup scan.</summary>
    private sealed class ScanState
    {
        internal HashSet<Type> Visited { get; } = [];

        internal HashSet<Type> OwnerTypes { get; } = [];

        internal List<Type> Unseen { get; } = [];

        internal HashSet<(Type, string)> WarnedSubjectIds { get; } = [];

        internal Dictionary<(string Type, string Property), CryptoShreddedPropertyProblems> Issues { get; } = [];

        /// <summary>Adds issues, merging the flags of the same (declaring type, property).</summary>
        internal void AddIssues(IEnumerable<CryptoShreddedPropertyIssue> issues)
        {
            foreach (var issue in issues)
            {
                var key = (issue.DeclaringTypeName, issue.PropertyName);
                Issues[key] = Issues.TryGetValue(key, out var existing) ? existing | issue.Problems : issue.Problems;
            }
        }
    }
}
