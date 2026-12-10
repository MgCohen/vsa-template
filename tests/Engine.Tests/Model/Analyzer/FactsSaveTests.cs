namespace CheckModel.Tests;

using Microsoft.CodeAnalysis;
using StateHelpers;
using Umpire.Architecture;
using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class FactsSaveTests {
    [Test]
    public void A_compile_with_an_umpireconfig_saves_its_facts_file_in_the_state_folder_with_no_msbuild_property() {
        using var build = Wrong();
        build.Config("");
        build.Write("Data/Store.cs", "namespace Sample;\npublic class Store : Screen, System.IDisposable {\n"
            + "    public void Dispose() { }\n}\n");

        build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        var saved = Saved(build, "Data.facts.json");
        Assert.Multiple(() => {
            Assert.That(saved.Format, Is.EqualTo(ProjectFacts.CurrentFormat));
            Assert.That(saved.ProjectFile, Is.Null);
            Assert.That(saved.Files.Select(f => f.Path), Is.EqualTo(new[] { "Data/Store.cs" }));
            var screen = saved.Externals.Single(t => t.Ref.FullName == "Sample.Screen");
            var lineage = new Lineage(saved.Types.Select(t => t.Type)).Of(screen.Type);
            Assert.That(lineage.Select(b => b.FullName), Is.EqualTo(new[] { "Sample.Screen", "System.Object" }));
        });
    }

    [Test]
    public void The_msbuild_extras_give_the_project_file_and_the_suffix() {
        using var build = Wrong();
        build.Config("[umpire]\narchitecture = \"Sample.SampleDefinition\"\n");
        build.Options["build_property.MSBuildProjectFullPath"] = Path.Combine(build.Block, "Data", "Data.csproj");
        build.Options["build_property.TargetFrameworks"] = "net8.0;net10.0";
        build.Options["build_property.TargetFramework"] = "net8.0";

        build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        var saved = Saved(build, "Data.net8.0.facts.json");
        Assert.Multiple(() => {
            Assert.That(saved.ProjectFile, Is.EqualTo("Data/Data.csproj"));
            Assert.That(saved.Target, Is.EqualTo("net8.0"));
        });
    }

    [Test]
    public void The_facts_give_the_kernel_chain_of_the_app_class() {
        using var build = new SampleBuild();
        build.Config("[umpire]\narchitecture = \"Sample.Other\"\n");
        build.Write("App/Kernels.cs", "namespace Umpire.Kernels;\npublic interface IAppEntry<TKernel>;\n"
            + "public abstract class Definition<TKernel>;\npublic abstract class Kernel;\n");
        build.Write("App/App.cs", "namespace Sample;\npublic class BaseKernel : Umpire.Kernels.Kernel;\n"
            + "public class AppKernel : BaseKernel;\n"
            + "public sealed class SampleApp : Umpire.Kernels.IAppEntry<AppKernel>;\n"
            + "public class BaseDefinition : Umpire.Kernels.Definition<BaseKernel>;\n"
            + "public class SampleDefinition : BaseDefinition;\n");

        build.Analyze(build.Compile("App", "App/Kernels.cs", "App/App.cs"));

        var saved = Saved(build, "App.facts.json");
        Assert.That(AppKernels.Of([saved]), Is.EqualTo(new[] { "Sample.AppKernel", "Sample.BaseKernel", "Umpire.Kernels.Kernel" }));
    }

    [Test]
    public void A_facts_file_of_another_project_with_the_same_assembly_name_stops_the_save_with_an_error() {
        using var build = Wrong();
        build.Config("");
        var file = FactsFileOf(build, "Data.facts.json");
        StateText.Save(file, FactsRows.Of("Data", [new CompiledFile("Other/Data.cs", false, [])]));
        Directory.CreateDirectory(Path.Combine(build.Block, "Other"));
        File.WriteAllText(Path.Combine(build.Block, "Other", "Data.cs"), "");
        build.Options["build_property.MSBuildProjectFullPath"] = Path.Combine(build.Block, "Data", "Data.csproj");

        var diagnostics = build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        Assert.Multiple(() => {
            var same = diagnostics.Single(d => d.Id == DataCodes.SameAssembly);
            Assert.That(same.Severity, Is.EqualTo(DiagnosticSeverity.Error));
            Assert.That(Saved(build, "Data.facts.json").Files.Select(f => f.Path), Is.EqualTo(new[] { "Other/Data.cs" }));
        });
    }

    [Test]
    public void A_facts_file_with_another_project_file_of_the_same_assembly_name_stops_the_save_with_an_error() {
        using var build = Wrong();
        build.Config("");
        var file = FactsFileOf(build, "Data.facts.json");
        StateText.Save(file, FactsRows.Of("Data", []) with { ProjectFile = "Other/Data.csproj" });
        Directory.CreateDirectory(Path.Combine(build.Block, "Other"));
        File.WriteAllText(Path.Combine(build.Block, "Other", "Data.csproj"), "<Project />");
        build.Options["build_property.MSBuildProjectFullPath"] = Path.Combine(build.Block, "Data", "Data.csproj");

        var diagnostics = build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        Assert.Multiple(() => {
            Assert.That(diagnostics.Single(d => d.Id == DataCodes.SameAssembly).Severity, Is.EqualTo(DiagnosticSeverity.Error));
            Assert.That(Saved(build, "Data.facts.json").ProjectFile, Is.EqualTo("Other/Data.csproj"));
        });
    }

    [Test]
    public void A_facts_file_of_a_project_that_no_longer_exists_is_written_over() {
        using var build = Wrong();
        build.Config("");
        var file = FactsFileOf(build, "Data.facts.json");
        StateText.Save(file, FactsRows.Of("Data", [new CompiledFile("Moved/Data.cs", false, [])]));
        build.Options["build_property.MSBuildProjectFullPath"] = Path.Combine(build.Block, "Data", "Data.csproj");

        var diagnostics = build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        Assert.Multiple(() => {
            Assert.That(diagnostics.Any(d => d.Id == DataCodes.SameAssembly), Is.False);
            Assert.That(Saved(build, "Data.facts.json").Files.Select(f => f.Path), Is.EqualTo(new[] { "Data/Store.cs" }));
        });
    }

    [Test]
    public void A_facts_file_of_another_version_is_written_over() {
        using var build = Wrong();
        build.Config("");
        var file = FactsFileOf(build, "Data.facts.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "{\"version\": 8, \"types\": [], \"id\": {\"project\": \"Data\"}}\n");
        build.Options["build_property.MSBuildProjectFullPath"] = Path.Combine(build.Block, "Data", "Data.csproj");

        var diagnostics = build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        Assert.Multiple(() => {
            Assert.That(diagnostics.Select(d => d.Id), Has.None.EqualTo(DataCodes.NotSaved));
            var saved = Saved(build, "Data.facts.json");
            Assert.That(saved.Files.Select(f => f.Path), Is.EqualTo(new[] { "Data/Store.cs" }));
        });
    }

    [Test]
    public void A_finding_that_two_targets_give_is_in_the_report_one_time() {
        using var build = Wrong();
        var data = build.Saved("Data");
        File.Delete(build.FactsFileOf("Data"));
        StateText.Save(build.Layout.FactsFile("Data", "net8.0;net10.0", "net8.0"), data with { Target = "net8.0" });
        StateText.Save(build.Layout.FactsFile("Data", "net8.0;net10.0", "net10.0"), data with { Target = "net10.0" });

        var report = build.Check();

        Assert.That(report.Findings.Where(f => f.Code == RuleCodes.WrongTrait), Has.Exactly(1).Items);
    }

    [Test]
    public void A_report_of_two_targets_names_both_targets() {
        using var build = Wrong();
        var data = build.Saved("Data");
        File.Delete(build.FactsFileOf("Data"));
        StateText.Save(build.Layout.FactsFile("Data", "net8.0;net10.0", "net8.0"), data with { Target = "net8.0" });
        StateText.Save(build.Layout.FactsFile("Data", "net8.0;net10.0", "net10.0"), data with { Target = "net10.0" });

        var report = build.Check();

        Assert.That(report.Metadata["targets"], Is.EqualTo("net10.0, net8.0"));
    }

    [Test]
    public void A_compile_with_no_Umpire_reference_or_with_a_source_in_an_ignored_folder_saves_no_facts_file() {
        using var build = new SampleBuild();
        build.Write("Ui/Screen.cs", "namespace Sample;\npublic class Screen;\n");
        build.Write("Library/PackageCache/Kit.cs", "namespace Kit;\npublic class Tool;\n");
        build.Write("Tools/Clock.cs", "namespace Tools;\npublic class Clock;\n");
        build.Config("umpire.architecture = \"Sample.Layers\"\numpire.check.ignored_folders = \"Tools\"\n");

        build.Analyze(build.Compile("Kit", "Library/PackageCache/Kit.cs"));
        build.Analyze(build.Compile("Clock", "Tools/Clock.cs"));
        build.ReferencesUmpire = false;
        build.Analyze(build.Compile("Plain", "Ui/Screen.cs"));
        build.ReferencesUmpire = true;
        build.Options["build_property.ProjectDir"] = build.Block;
        build.Analyze(build.Compile("Sample", "Ui/Screen.cs"));

        Assert.Multiple(() => {
            Assert.That(build.FactsFiles.Select(Path.GetFileName), Is.EqualTo(new[] { "Sample.facts.json" }));
            Assert.That(build.Saved().NotCompiled, Is.Empty);
        });
    }

    static string FactsFileOf(SampleBuild build, string name) => Path.Combine(build.Block, "State", "Facts", name);

    static ProjectFacts Saved(SampleBuild build, string name) => SampleBuild.Read(FactsFileOf(build, name));

    static SampleBuild Wrong() {
        var build = new SampleBuild();
        build.Save(Samples.Layers with { Traits = [Samples.Static(Samples.Data)] });
        build.Write("Ui/Screen.cs", "namespace Sample;\npublic class Screen;\n");
        build.Write("Data/Store.cs", "namespace Sample;\npublic class Store {\n    public object Make() => new Screen();\n}\n");
        var ui = build.Compile("Ui", "Ui/Screen.cs");
        build.Analyze(ui);
        build.Analyze(build.Compile("Data", [ui], "Data/Store.cs"));
        return build;
    }
}
