using System.Reflection;

using Encina.Marten.Projections;

using Marten.Events.Projections;

namespace Encina.UnitTests.Testing.Architecture;

/// <summary>
/// Issue #5613 (also #5326): every projection class of <c>src/Encina.Compliance.*</c> must be registered by the
/// Marten registration of its package. An unregistered projection fails silently: events are appended, no read
/// model is written, every query finds nothing.
/// </summary>
/// <remarks>
/// The packages are enumerated from the repository's <c>src/</c> folder, so a new compliance package is checked
/// without editing this file (it only needs a project reference from this test project). The registration methods
/// are found by reflection (public static <c>*MartenExtensions</c> methods taking the service collection), run on an
/// empty collection, and the resulting <see cref="ProjectionRegistry"/> is inspected.
/// </remarks>
public sealed class ComplianceProjectionRegistrationTests
{
    private static readonly string[] MartenProjectionBaseTypeNames =
    [
        "EventProjection", "SingleStreamProjection", "MultiStreamProjection", "ProjectionBase", "GeneratedProjection",
    ];

    [Fact]
    public void EveryComplianceProjectionIsRegisteredByItsPackage()
    {
        var violations = LoadComplianceAssemblies()
            .SelectMany(assembly => FindUnregistered(
                GetLoadableTypes(assembly).Where(IsProjection),
                RegisteredProjections(assembly)))
            .ToList();

        violations.ShouldBeEmpty(
            "each projection needs AddProjection<TProjection, TReadModel>() in its package's Marten registration: "
            + string.Join(", ", violations));
    }

    [Fact]
    public void Scan_FindsComplianceProjectionsAndRegistrations()
    {
        var assemblies = LoadComplianceAssemblies();

        var projections = assemblies.SelectMany(GetLoadableTypes).Where(IsProjection).Select(t => t.Name).ToList();
        projections.ShouldContain("ConsentProjection");
        projections.ShouldContain("LawfulBasisProjection");
        projections.ShouldContain("LIAProjection");

        assemblies.SelectMany(RegisteredProjections).Select(t => t.Name).ShouldContain("ConsentProjection");
    }

    [Fact]
    public void Rule_FailsForAProjectionNobodyRegisters()
    {
        // The fixture derives from a Marten base type, so this also proves that branch of the predicate.
        IsProjection(typeof(UnregisteredProjection)).ShouldBeTrue();
        FindUnregistered([typeof(UnregisteredProjection)], []).ShouldHaveSingleItem()
            .ShouldContain(nameof(UnregisteredProjection));
    }

    [Fact]
    public void Rule_PassesForARegisteredProjection()
    {
        FindUnregistered([typeof(UnregisteredProjection)], [typeof(UnregisteredProjection)]).ShouldBeEmpty();
    }

    private static IEnumerable<string> FindUnregistered(IEnumerable<Type> projections, IEnumerable<Type> registered)
    {
        var registeredSet = registered.ToHashSet();
        return projections.Where(t => !registeredSet.Contains(t)).Select(t => t.FullName!).ToList();
    }

    private static List<Type> RegisteredProjections(Assembly assembly)
    {
        var registrations = GetLoadableTypes(assembly)
            .Where(t => t.IsClass && t.IsAbstract && t.IsSealed && t.Name.EndsWith("MartenExtensions", StringComparison.Ordinal))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(m => m.ReturnType == typeof(IServiceCollection)
                && m.GetParameters() is [{ } only]
                && only.ParameterType == typeof(IServiceCollection));

        var registered = new List<Type>();
        foreach (var method in registrations)
        {
            var services = new ServiceCollection();
            method.Invoke(null, [services]);

            using var provider = services.BuildServiceProvider();

            // A registration with no AddProjection has no registry at all: nothing is registered.
            var registry = provider.GetService<ProjectionRegistry>();
            if (registry is not null)
            {
                registered.AddRange(registry.GetAllProjections().Select(r => r.ProjectionType));
            }
        }

        return registered;
    }

    private static bool IsProjection(Type type)
    {
        if (!type.IsClass || type.IsAbstract)
        {
            return false;
        }

        for (var b = type.BaseType; b is not null; b = b.BaseType)
        {
            var name = b.IsGenericType ? b.GetGenericTypeDefinition().Name.Split('`')[0] : b.Name;
            if (MartenProjectionBaseTypeNames.Contains(name, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return type.GetInterfaces().Any(i => i.Name.Split('`')[0] == "IProjection");
    }

    private static List<Assembly> LoadComplianceAssemblies()
    {
        var source = Path.Combine(FindRepositoryRoot(), "src");

        return Directory.EnumerateDirectories(source, "Encina.Compliance.*")
            .Where(dir => Directory.EnumerateFiles(dir, "*.csproj").Any())
            .Select(dir => Path.GetFileName(dir))
            .Order(StringComparer.Ordinal)
            .Select(name => Assembly.Load(new AssemblyName(name)))
            .ToList();
    }

    private static string FindRepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Encina.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException($"Encina.slnx not found above {AppContext.BaseDirectory}.");
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }

    // Nested in a test class of a test assembly: never picked up by the compliance scan.
    private sealed class UnregisteredProjection : EventProjection;
}
