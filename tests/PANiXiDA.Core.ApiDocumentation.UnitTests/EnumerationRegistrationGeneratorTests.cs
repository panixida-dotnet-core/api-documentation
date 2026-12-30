using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using PANiXiDA.Core.ApiDocumentation.SourceGenerators;
using PANiXiDA.Core.ApiDocumentation.Tests.Domain.Common.Enumerations;
using PANiXiDA.Core.Domain.Enumerations;

namespace PANiXiDA.Core.ApiDocumentation.UnitTests;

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

    private static GeneratorDriverRunResult Generate(OutputKind kind, bool includeDomain, bool includeModule)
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

        var compilation = CSharpCompilation.Create("Example.Host",
            [CSharpSyntaxTree.ParseText("class Program { static void Main() { } }", cancellationToken: token)],
            assemblies.Select(path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(kind));
        var driver = CSharpGeneratorDriver.Create(new EnumerationRegistrationGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, token);

        diagnostics.ShouldBeEmpty();
        updated.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
        return driver.GetRunResult();
    }
}
