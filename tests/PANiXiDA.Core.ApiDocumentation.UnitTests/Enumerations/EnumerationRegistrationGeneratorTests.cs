using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using PANiXiDA.Core.ApiDocumentation.Enumerations;
using PANiXiDA.Core.ApiDocumentation.SourceGenerators;
using PANiXiDA.Core.ApiDocumentation.Tests.Domain.Common.Enumerations;
using PANiXiDA.Core.Domain.Enumerations;

namespace PANiXiDA.Core.ApiDocumentation.UnitTests.Enumerations;

public sealed class EnumerationRegistrationGeneratorTests
{
    [Fact(DisplayName = "Generated registrations compile against the referenced domain assembly without implicit usings")]
    public void CompilesGeneratedRegistrations()
    {
        var result = Generate(OutputKind.ConsoleApplication, includeDomain: true, includeModule: true);

        result.GeneratedTrees.Length.ShouldBe(1);
    }

    [Theory(DisplayName = "Libraries and applications without domain enumerations do not receive registrations")]
    [InlineData(OutputKind.DynamicallyLinkedLibrary, true, true)]
    [InlineData(OutputKind.ConsoleApplication, false, false)]
    [InlineData(OutputKind.ConsoleApplication, true, false)]
    public void SkipsUnrelatedCompilations(OutputKind kind, bool includeDomain, bool includeModule)
    {
        Generate(kind, includeDomain, includeModule).GeneratedTrees.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Nested enumeration labels require a readable public instance string property")]
    [InlineData("public string DisplayName => Name;", true)]
    [InlineData("public int DisplayName => Id;", false)]
    [InlineData("public static string DisplayName => string.Empty;", false)]
    [InlineData("public string DisplayName;", false)]
    [InlineData("public string DisplayName { set { } }", false)]
    [InlineData("public string DisplayName { private get; set; }", false)]
    [InlineData("[System.Runtime.CompilerServices.IndexerName(\"DisplayName\")] public string this[int index] => Name;", false)]
    public void DiscoversOnlySupportedLabels(string member, bool expected)
    {
        var source = $$"""
            using PANiXiDA.Core.Domain.Enumerations;

            public class Container
            {
                public sealed class Option : Enumeration<Option>
                {
                    private Option() : base(1, "One") { }
                    public static Option[] GetAll() => [new Option()];
                    {{member}}
                }
            }
            """;

        var result = Generate(OutputKind.ConsoleApplication, includeDomain: true, includeModule: false, source);
        var generated = result.GeneratedTrees.Single().ToString();
        generated.ShouldContain("Container.Option.GetAll()");
        generated.Contains("value.DisplayName", StringComparison.Ordinal).ShouldBe(expected);
    }

    private static GeneratorDriverRunResult Generate(OutputKind kind, bool includeDomain, bool includeModule, string? source = null)
    {
        var token = TestContext.Current.CancellationToken;
        var assemblies = new List<string>
        {
            typeof(object).Assembly.Location,
            typeof(Enumerable).Assembly.Location,
            typeof(ApiEnumerationCatalog).Assembly.Location,
            Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "System.Runtime.dll")
        };
        if (includeDomain)
        {
            assemblies.Add(typeof(Enumeration<>).Assembly.Location);
        }

        if (includeModule)
        {
            assemblies.Add(typeof(FileType).Assembly.Location);
        }

        var references = assemblies.Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)).ToList();
        if (source is not null)
        {
            var module = CSharpCompilation.Create("Example.Domain",
                [CSharpSyntaxTree.ParseText(source, cancellationToken: token)], references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            module.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
            references.Add(module.ToMetadataReference());
        }

        var compilation = CSharpCompilation.Create("Example.Host",
            [CSharpSyntaxTree.ParseText("class Program { static void Main() { } }", cancellationToken: token)],
            references,
            new CSharpCompilationOptions(kind));
        var driver = CSharpGeneratorDriver.Create(new EnumerationRegistrationGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, token);

        diagnostics.ShouldBeEmpty();
        updated.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        return driver.GetRunResult();
    }
}
