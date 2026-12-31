using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace KubernetesClient.StrategicPatch.SourceGenerators.Tests;

/// <summary>
/// Runs the real generator in this process. The build runs it inside the compiler, where neither a debugger on
/// the tests nor their coverage reaches it; <see cref="GeneratedProviderRoundTripTests"/> checks what that run emitted.
/// </summary>
[TestClass]
public sealed class StrategicMergePatchGeneratorTests
{
    [TestMethod]
    public void Generator_EmitsAProviderThatCompiles()
    {
        // Every assembly this process may load: the library the emitted code refers to, and the runtime.
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));
        var consumer = CSharpCompilation.Create(
            "ConsumerAssembly",
            [CSharpSyntaxTree.ParseText("namespace Consumer { public sealed class C { } }")],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = CSharpGeneratorDriver.Create(new StrategicMergePatchGenerator())
            .RunGeneratorsAndUpdateCompilation(consumer, out var output, out var reported);

        Assert.IsEmpty(reported.Where(d => d.Severity >= DiagnosticSeverity.Warning));
        var result = driver.GetRunResult().Results.Single();
        Assert.IsNull(result.Exception);
        Assert.AreEqual("GeneratedStrategicPatchSchemaProvider.g.cs", result.GeneratedSources.Single().HintName);
        Assert.IsEmpty(output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        Assert.IsNotNull(output.Assembly.GetTypeByMetadataName(
            "KubernetesClient.StrategicPatch.Generated.GeneratedStrategicPatchSchemaProvider"));
    }
}
