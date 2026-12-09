using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tests.Shared;
using UmpireEngine;

namespace Rules.Tests;

public sealed class ConfigSearchTests {
    [Test]
    public void A_project_with_only_a_shared_build_file_searches_from_its_project_folder() {
        using var temp = TempScope.Create();
        var project = Directory.CreateDirectory(Path.Combine(temp.Path, "Lib")).FullName + Path.DirectorySeparatorChar;
        var polyfill = SourceFile(temp.Path, "build", "Polyfills~", "IsExternalInit.cs");

        var folders = CompileRun.ConfigSearchFolders(CompilationOf(polyfill), project);

        Assert.That(folders, Is.EqualTo(new[] { project }));
    }

    [Test]
    public void A_project_with_its_own_source_file_searches_from_its_source_folders() {
        using var temp = TempScope.Create();
        var project = Directory.CreateDirectory(Path.Combine(temp.Path, "Lib")).FullName;
        var own = SourceFile(temp.Path, "Lib", "Code", "Item.cs");
        var polyfill = SourceFile(temp.Path, "build", "Polyfills~", "IsExternalInit.cs");

        var folders = CompileRun.ConfigSearchFolders(CompilationOf(own, polyfill), project);

        Assert.That(folders, Is.EqualTo(new[] { Path.GetDirectoryName(own) }));
    }

    static string SourceFile(string root, params string[] parts) {
        var file = Path.Combine([root, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "class A;");
        return file;
    }

    static CSharpCompilation CompilationOf(params string[] files) =>
        CSharpCompilation.Create(
            "Lib",
            files.Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file)));
}
