using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace PANiXiDA.Core.ApiDocumentation.Enumerations;

/// <summary>Provides the domain enumerations discovered at compile time for one application.</summary>
public sealed class ApiEnumerationCatalog
{
    private static readonly ConditionalWeakTable<Assembly, ApiEnumerationCatalog> Catalogs = [];
    private readonly ConcurrentDictionary<string, Lazy<IReadOnlyList<ApiEnumeration>>> _modules = new(StringComparer.Ordinal);

    private ApiEnumerationCatalog()
    {
    }

    /// <summary>Gets the catalog generated for a specific host assembly.</summary>
    /// <param name="assembly">The host assembly, or null when the process has no managed entry assembly.</param>
    /// <returns>The host's catalog, empty when no enumerations were discovered.</returns>
    public static ApiEnumerationCatalog ForAssembly(Assembly? assembly)
    {
        if (assembly is null)
        {
            return new ApiEnumerationCatalog();
        }

        RuntimeHelpers.RunModuleConstructor(assembly.ManifestModule.ModuleHandle);
        return Catalogs.GetValue(assembly, static _ => new ApiEnumerationCatalog());
    }

    /// <summary>Registers the generated factory for one referenced domain assembly.</summary>
    /// <param name="host">The assembly containing the generated registration.</param>
    /// <param name="domainAssemblyName">The simple name of the domain assembly.</param>
    /// <param name="factory">The generated enumeration factory.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void RegisterAssembly(Assembly host, string domainAssemblyName, Func<ApiEnumeration[]> factory)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(domainAssemblyName);
        ArgumentNullException.ThrowIfNull(factory);
        var catalog = Catalogs.GetValue(host, static _ => new ApiEnumerationCatalog());
        if (!catalog._modules.TryAdd(domainAssemblyName, new(() => CreateSnapshot(domainAssemblyName, factory()))))
        {
            throw new InvalidOperationException($"Domain assembly '{domainAssemblyName}' is registered more than once.");
        }
    }

    /// <summary>Gets the enumerations for a module by its domain or presentation assembly name.</summary>
    /// <param name="assemblyName">A simple assembly name such as Games.Domain or Games.Presentation.</param>
    /// <returns>Enumerations ordered by type name, or an empty list for an unknown module.</returns>
    public IReadOnlyList<ApiEnumeration> GetEnumerations(string assemblyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assemblyName);
        const string presentationSuffix = ".Presentation";
        var domain = assemblyName.EndsWith(presentationSuffix, StringComparison.Ordinal)
            ? assemblyName[..^presentationSuffix.Length] + ".Domain"
            : assemblyName;
        return _modules.TryGetValue(domain, out var enumerations) ? enumerations.Value : [];
    }

    private static ReadOnlyCollection<ApiEnumeration> CreateSnapshot(string assemblyName, ApiEnumeration[] enumerations)
    {
        if (enumerations is null || enumerations.Any(item => item is null))
        {
            throw new InvalidOperationException($"The enumeration factory for '{assemblyName}' returned invalid metadata.");
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        var duplicate = enumerations.FirstOrDefault(item => !names.Add(item.Name));
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"Enumeration '{duplicate.Name}' is defined more than once in '{assemblyName}'.");
        }

        return Array.AsReadOnly(enumerations.OrderBy(item => item.Name, StringComparer.Ordinal).ToArray());
    }
}
