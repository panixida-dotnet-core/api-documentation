using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.ApiDocumentation.DependencyInjection;
using PANiXiDA.Core.ApiDocumentation.Enumerations;
using PANiXiDA.Core.ApiDocumentation.Tests.Domain.Common.Enumerations;

namespace PANiXiDA.Core.ApiDocumentation.UnitTests.Enumerations;

public sealed class ApiEnumerationCatalogTests
{
    private const string Domain = "PANiXiDA.Core.ApiDocumentation.Tests.Domain";
    private const string Presentation = "PANiXiDA.Core.ApiDocumentation.Tests.Presentation";

    [Fact(DisplayName = "Schema registration discovers public domain enumerations and preserves domain order and labels")]
    public void RegistersGeneratedEnumerations()
    {
        var services = new ServiceCollection();
        services.AddApiDocumentationSchemas().AddApiDocumentationSchemas();
        using var provider = services.BuildServiceProvider();

        var catalog = provider.GetServices<ApiEnumerationCatalog>().Single();
        var enumerations = catalog.GetEnumerations(Presentation);

        enumerations.ShouldBeSameAs(catalog.GetEnumerations(Domain));
        enumerations.Select(item => item.Name).ShouldBe([nameof(FileStatus), nameof(FileType)]);
        var status = enumerations[0].Values.Single();
        status.Id.ShouldBe(FileStatus.Ready.Id);
        status.Name.ShouldBe(FileStatus.Ready.Name);
        status.DisplayName.ShouldBeNull();
        var fileTypes = enumerations[1].Values;
        fileTypes.Select(item => item.Name).ShouldBe(FileType.GetAll().Select(item => item.Name));
        fileTypes.Select(item => item.Id).ShouldBe(FileType.GetAll().Select(item => item.Id));
        fileTypes.Select(item => item.DisplayName).ShouldBe(FileType.GetAll().Select(item => item.DisplayName));
        catalog.GetEnumerations("Other.Presentation").ShouldBeEmpty();
    }

    [Fact(DisplayName = "An in-process host can select its own catalog before or after schema registration")]
    public void UsesTheSelectedApplicationAssembly()
    {
        var application = typeof(FileType).Assembly;
        const string module = "Hosted.Domain";
        ApiEnumerationCatalog.RegisterAssembly(application, module, () => [new("HostedStatus", [])]);
        var services = new ServiceCollection();
        services.AddApiDocumentationSchemas();
        services.AddApiEnumerationCatalog(application);
        services.AddApiDocumentationSchemas();
        using var provider = services.BuildServiceProvider();

        var catalog = provider.GetServices<ApiEnumerationCatalog>().Single();

        catalog.GetEnumerations(module).Single().Name.ShouldBe("HostedStatus");
        catalog.GetEnumerations(Domain).ShouldBeEmpty();
        ApiEnumerationCatalog.ForAssembly(typeof(ApiEnumerationCatalogTests).Assembly).GetEnumerations(module).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Hosts without registrations or a managed entry assembly have an empty catalog")]
    public void SupportsHostsWithoutRegistrations()
    {
        ApiEnumerationCatalog.ForAssembly(typeof(ApiEnumerationCatalog).Assembly).GetEnumerations(Domain).ShouldBeEmpty();
        ApiEnumerationCatalog.ForAssembly(null).GetEnumerations(Domain).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Registrations are isolated by host and evaluated once per requested module")]
    public void ResolvesOnlyTheRequestedModule()
    {
        var host = typeof(FileType).Assembly;
        var calls = 0;
        ApiEnumerationCatalog.RegisterAssembly(host, "Example.Domain", () =>
        {
            calls++;
            return [new("Status", [])];
        });
        var catalog = ApiEnumerationCatalog.ForAssembly(host);

        catalog.GetEnumerations(Domain).ShouldBeEmpty();
        calls.ShouldBe(0);
        var items = catalog.GetEnumerations("Example.Presentation");

        items.Single().Name.ShouldBe("Status");
        catalog.GetEnumerations("Example.Domain").ShouldBeSameAs(items);
        calls.ShouldBe(1);
        ApiEnumerationCatalog.ForAssembly(typeof(ApiEnumerationCatalogTests).Assembly)
            .GetEnumerations("Example.Domain").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Duplicate modules and duplicate names within a module fail explicitly")]
    public void RejectsAmbiguousRegistrations()
    {
        var host = typeof(FileType).Assembly;
        const string module = "Duplicates.Domain";
        ApiEnumerationCatalog.RegisterAssembly(host, module, () => [new("Status", []), new("Status", [])]);

        Should.Throw<InvalidOperationException>(() => ApiEnumerationCatalog.RegisterAssembly(host, module, () => []));
        var exception = Should.Throw<InvalidOperationException>(() => ApiEnumerationCatalog.ForAssembly(host).GetEnumerations(module));
        exception.Message.ShouldContain("Status");
        exception.Message.ShouldContain(module);
    }

    [Fact(DisplayName = "Factories must return a collection of non-null enumerations")]
    public void RejectsInvalidMetadata()
    {
        var host = typeof(FileType).Assembly;
        ApiEnumerationCatalog.RegisterAssembly(host, "Missing.Domain", () => null!);
        ApiEnumerationCatalog.RegisterAssembly(host, "Invalid.Domain", () => [null!]);

        var catalog = ApiEnumerationCatalog.ForAssembly(host);
        Should.Throw<InvalidOperationException>(() => catalog.GetEnumerations("Missing.Domain"));
        Should.Throw<InvalidOperationException>(() => catalog.GetEnumerations("Invalid.Domain"));
    }

    [Fact(DisplayName = "Catalog registration and lookup reject invalid arguments")]
    public void ValidatesRegistrations()
    {
        var host = typeof(FileType).Assembly;
        Should.Throw<ArgumentNullException>(() => ServiceCollectionExtensions.AddApiEnumerationCatalog(null!, host));
        Should.Throw<ArgumentNullException>(() => new ServiceCollection().AddApiEnumerationCatalog(null!));
        Should.Throw<ArgumentNullException>(() => ApiEnumerationCatalog.RegisterAssembly(null!, Domain, () => []));
        Should.Throw<ArgumentException>(() => ApiEnumerationCatalog.RegisterAssembly(host, " ", () => []));
        Should.Throw<ArgumentNullException>(() => ApiEnumerationCatalog.RegisterAssembly(host, Domain, null!));
        Should.Throw<ArgumentException>(() => ApiEnumerationCatalog.ForAssembly(host).GetEnumerations(""));
    }

    [Fact(DisplayName = "Enumeration metadata validates and snapshots supplied values")]
    public void ValidatesEnumerationValues()
    {
        var values = new List<ApiEnumerationValue> { new(1, "Ready") };
        var enumeration = new ApiEnumeration("Status", values);
        values.Clear();

        enumeration.Values.Single().Name.ShouldBe("Ready");
        Should.Throw<ArgumentException>(() => new ApiEnumerationValue(0, " "));
        Should.Throw<ArgumentException>(() => new ApiEnumeration("", []));
        Should.Throw<ArgumentNullException>(() => new ApiEnumeration("Status", null!));
        Should.Throw<ArgumentException>(() => new ApiEnumeration("Status", [null!]));
    }
}
