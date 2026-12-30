using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json.Serialization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using PANiXiDA.Core.ApiDocumentation.Enumerations;

namespace PANiXiDA.Core.ApiDocumentation.DependencyInjection;

/// <summary>Registers renderer-independent API documentation services.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers one transport source and the common catalog.</summary>
    /// <typeparam name="TSource">The document source implementation.</typeparam>
    /// <param name="services">The application services.</param>
    /// <returns>The application services.</returns>
    public static IServiceCollection AddApiDocumentSource<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TSource>(this IServiceCollection services)
        where TSource : class, IApiDocumentSource
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<ApiDocumentCatalog>();
        services.AddApiDocumentationSchemas();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IApiDocumentSource, TSource>());
        return services;
    }

    /// <summary>Selects the application catalog when a different assembly starts the process.</summary>
    /// <param name="services">The application services.</param>
    /// <param name="applicationAssembly">The executable assembly that owns the generated registrations.</param>
    /// <returns>The application services.</returns>
    public static IServiceCollection AddApiEnumerationCatalog(this IServiceCollection services, Assembly applicationAssembly)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(applicationAssembly);
        return services.Replace(ServiceDescriptor.Singleton(ApiEnumerationCatalog.ForAssembly(applicationAssembly)));
    }

    /// <summary>Registers generated domain enumerations and schemas for documented messages and results.</summary>
    /// <param name="services">The application services.</param>
    /// <param name="contexts">JSON contexts matching the application's payload serialization.</param>
    /// <returns>The application services.</returns>
    public static IServiceCollection AddApiDocumentationSchemas(this IServiceCollection services,
        params JsonSerializerContext[] contexts)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(contexts);
        if (contexts.Any(context => context is null))
        {
            throw new ArgumentException("JSON contexts must not contain null.", nameof(contexts));
        }

        services.TryAddSingleton<ApiSchemaRegistry>();
        services.TryAddSingleton(_ => ApiEnumerationCatalog.ForAssembly(Assembly.GetEntryAssembly()));
        foreach (var context in contexts)
        {
            services.AddSingleton(context);
        }

        return services;
    }
}
