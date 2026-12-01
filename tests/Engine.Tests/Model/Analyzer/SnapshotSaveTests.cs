namespace CheckModel.Tests;

using Microsoft.CodeAnalysis;
using Umpire.CheckModel;

public sealed class SnapshotSaveTests {
    [Test]
    public void A_compile_with_an_umpireconfig_saves_its_snapshot_in_the_state_folder_with_no_msbuild_property() {
        using var build = Wrong();
        build.Config("");
        build.Write("Data/Store.cs", "namespace Sample;\npublic class Store : Screen, System.IDisposable {\n"
            + "    public void Dispose() { }\n}\n");

        build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        var saved = Saved(build, "Data.snapshot.json");
        Assert.Multiple(() => {
            Assert.That(saved.Format, Is.EqualTo(Snapshot.CurrentFormat));
            Assert.That(saved.Block, Is.EqualTo("."));
            Assert.That(saved.ProjectFile, Is.Null);
            Assert.That(saved.Architecture, Is.Null);
            Assert.That(saved.Files.Select(f => f.Path), Is.EqualTo(new[] { "Store.cs" }));
            var screen = saved.Externals!.Single();
            Assert.That(screen.Content.Bases.Select(b => b.FullName), Is.EqualTo(new[] { "Sample.Screen" }));
        });
    }

    [Test]
    public void The_msbuild_extras_give_the_project_file_and_the_suffix_and_the_config_gives_the_architecture() {
        using var build = Wrong();
        build.Config("[umpire]\narchitecture = \"Sample.SampleArchitecture\"\n");
        build.Options["build_property.MSBuildProjectFullPath"] = Path.Combine(build.Block, "Data", "Data.csproj");
        build.Options["build_property.TargetFrameworks"] = "net8.0;net10.0";
        build.Options["build_property.TargetFramework"] = "net8.0";

        build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        var saved = Saved(build, "Data.net8.0.snapshot.json");
        Assert.Multiple(() => {
            Assert.That(saved.ProjectFile, Is.EqualTo("Data/Data.csproj"));
            Assert.That(saved.Target, Is.EqualTo("net8.0"));
            Assert.That(saved.Architecture, Is.EqualTo("Sample.SampleArchitecture"));
        });
    }

    [Test]
    public void The_kernel_of_the_app_class_selects_the_architecture_before_the_config() {
        using var build = new SampleBuild("App");
        build.Config("[umpire]\narchitecture = \"Sample.Other\"\n");
        build.Write("App/Kernels.cs", "namespace Umpire.Kernels;\npublic interface IAppEntry<TKernel>;\n"
            + "public abstract class Architecture<TKernel>;\npublic abstract class Kernel;\n");
        build.Write("App/App.cs", "namespace Sample;\npublic class BaseKernel : Umpire.Kernels.Kernel;\n"
            + "public class AppKernel : BaseKernel;\n"
            + "public sealed class SampleApp : Umpire.Kernels.IAppEntry<AppKernel>;\n"
            + "public class BaseArchitecture : Umpire.Kernels.Architecture<BaseKernel>;\n"
            + "public class SampleArchitecture : BaseArchitecture;\n");

        build.Analyze(build.Compile("App", "App/Kernels.cs", "App/App.cs"));

        var saved = Saved(build, "App.snapshot.json");
        Assert.That(saved.Architecture, Is.EqualTo("Sample.BaseArchitecture"));
    }

    [Test]
    public void A_snapshot_of_another_project_with_the_same_assembly_name_stops_the_save_with_an_error() {
        using var build = Wrong();
        build.Config("");
        var file = SnapshotFile(build, "Data.snapshot.json");
        StateFolder.SaveSnapshot(file, Snapshot.Of("Data", []) with { ProjectFile = "Other/Data.csproj" });
        Directory.CreateDirectory(Path.Combine(build.Block, "Other"));
        File.WriteAllText(Path.Combine(build.Block, "Other", "Data.csproj"), "<Project />");
        build.Options["build_property.MSBuildProjectFullPath"] = Path.Combine(build.Block, "Data", "Data.csproj");

        var diagnostics = build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        Assert.Multiple(() => {
            var same = diagnostics.Single(d => d.Id == DataCodes.SameAssembly);
            Assert.That(same.Severity, Is.EqualTo(DiagnosticSeverity.Error));
            Assert.That(SnapshotText.Read(File.ReadAllText(file)).ProjectFile, Is.EqualTo("Other/Data.csproj"));
        });
    }

    [Test]
    public void A_snapshot_of_a_project_that_no_longer_exists_is_written_over() {
        using var build = Wrong();
        build.Config("");
        var file = SnapshotFile(build, "Data.snapshot.json");
        StateFolder.SaveSnapshot(file, Snapshot.Of("Data", []) with { ProjectFile = "Moved/Data.csproj" });
        build.Options["build_property.MSBuildProjectFullPath"] = Path.Combine(build.Block, "Data", "Data.csproj");

        var diagnostics = build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Screen.cs")], "Data/Store.cs"));

        Assert.Multiple(() => {
            Assert.That(diagnostics.Any(d => d.Id == DataCodes.SameAssembly), Is.False);
            Assert.That(SnapshotText.Read(File.ReadAllText(file)).ProjectFile, Is.EqualTo("Data/Data.csproj"));
        });
    }

    [Test]
    public void A_finding_that_two_targets_give_is_in_the_report_one_time() {
        using var build = Wrong();
        var data = build.Saved("Data");
        File.Delete(build.SnapshotFile("Data"));
        StateFolder.SaveSnapshot(build.Layout.SnapshotFile("Data", "net8.0;net10.0", "net8.0"), data with { Target = "net8.0" });
        StateFolder.SaveSnapshot(build.Layout.SnapshotFile("Data", "net8.0;net10.0", "net10.0"), data with { Target = "net10.0" });

        var report = build.Check();

        Assert.Multiple(() => {
            Assert.That(report.Findings.Where(f => f.Code == RuleCodes.DeniedUse), Has.Exactly(1).Items);
            Assert.That(report.Metadata["targets"], Is.EqualTo("net10.0, net8.0"));
        });
    }

    [Test]
    public void A_compile_with_no_Umpire_reference_or_with_a_source_in_an_ignored_folder_saves_no_snapshot() {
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
            Assert.That(build.SnapshotFiles.Select(Path.GetFileName), Is.EqualTo(new[] { "Sample.snapshot.json" }));
            Assert.That(build.Saved().NotCompiled, Is.Empty);
        });
    }

    static string SnapshotFile(SampleBuild build, string name) => Path.Combine(build.Block, "State", "Snapshots", name);

    static Snapshot Saved(SampleBuild build, string name) =>
        SnapshotText.Read(File.ReadAllText(SnapshotFile(build, name)));

    static SampleBuild Wrong() {
        var build = new SampleBuild("Ui", "Data");
        build.Write("Ui/Screen.cs", "namespace Sample;\npublic class Screen;\n");
        build.Write("Data/Store.cs", "namespace Sample;\npublic class Store {\n    public object Make() => new Screen();\n}\n");
        var ui = build.Compile("Ui", "Ui/Screen.cs");
        build.Analyze(ui);
        build.Analyze(build.Compile("Data", [ui], "Data/Store.cs"));
        return build;
    }
}
