using Changes.Domain.Shared;
using Changes.Infrastructure;
using CheckModel.Tests.Probe;
using Facts.Domain.Shared;
using Facts.Infrastructure.Json;
using Jobs.Slices.BuildJob;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Tests.Shared;
using Umpire.CheckModel;
using Umpire.Config;
using Umpire.IO;
using Umpire.Kernels;
using UmpireEngine;

namespace Engine.Tests;

[NonParallelizable]
public sealed class ChangesTests {
    static readonly string notes = Repo.Path("tests", "Fixtures", "Notes");
    static readonly StampInputs inputs = new(
        "engine", "run", "App", "definition", [new StampInput("A.facts.json", "facts")],
        [new StampInput(".umpireconfig", "config")], [new StampInput("dll|A.dll", "dll")]);

    IDisposable? notesStamps;

    [SetUp]
    public void Delete() {
        notesStamps = FixtureLock.Take("Notes");
        RunEngineTests.DeleteBlockStamps(notes);
    }

    [TearDown]
    public void Free() => notesStamps?.Dispose();

    [Test]
    public async Task A_check_with_no_finding_writes_the_root_stamp_with_the_path_of_the_folder() {
        var result = await RunEngineTests.Run(project: notes);

        Assert.That(result.ExitCode, Is.Zero, string.Join("\n", result.Lines));
        var stamp = RunEngineTests.BlockStampFiles(notes).Single(file => Path.GetFileName(file) == "root.stamp");
        var stamps = StampFiles.In(new JsonFiles([]), Path.GetDirectoryName(stamp)!);
        Assert.That(StampFiles.Read(stamps, ".")?.Id, Is.EqualTo("."));
    }

    [Test]
    public async Task Another_mode_does_not_stop_the_skip() {
        await RunEngineTests.Run(project: notes, mode: ReportMode.Error);

        var result = await RunEngineTests.Run(project: notes, mode: ReportMode.Warn);

        Assert.That(result.Lines, Has.Some.Contains("UMP030202").And.Contains(notes), string.Join("\n", result.Lines));
    }

    [Test]
    public async Task A_block_with_a_rule_warning_skips_its_check_and_gives_the_same_lines_again() {
        var folder = TempFolder.Create();
        var findings = Path.Combine(folder, "replay.sarif");
        try {
            var first = await RunWithProbe(findings);
            var second = await RunWithProbe(findings);

            Assert.That(first.Lines, Has.Some.Contains($"warning {ProbeCheck.ProbeCode}").And.None.Contains("UMP030202"));
            Assert.That(second.Lines, Has.Some.Contains("UMP030202").And.Contains(notes), string.Join(" | ", second.Lines));
            Assert.That(second.Lines.Where(l => !l.Contains("UMP030202", StringComparison.Ordinal)), Is.EqualTo(first.Lines));
        } finally {
            TempFolder.Delete(folder);
        }
    }

    [Test]
    public void The_same_inputs_give_the_same_value() =>
        Assert.That((inputs with { }).Value(), Is.EqualTo(inputs.Value()));

    [Test]
    public void A_change_of_each_input_changes_the_value() {
        string[] values = [
            inputs.Value(),
            (inputs with { Engine = "other" }).Value(),
            (inputs with { Run = "other" }).Value(),
            (inputs with { Target = "Definition: Other" }).Value(),
            (inputs with { Definition = "other" }).Value(),
            (inputs with { Facts = [new StampInput("A.facts.json", "other")] }).Value(),
            (inputs with { Configs = [new StampInput(".umpireconfig", "other")] }).Value(),
            (inputs with { Bin = [new StampInput("dll|A.dll", "other")] }).Value(),
        ];

        Assert.That(values, Is.Unique);
    }

    [Test]
    public void The_line_ends_of_a_file_do_not_change_the_hash() =>
        Assert.That(StampScope.HashOf("a\r\nb"), Is.EqualTo(StampScope.HashOf("a\nb")));

    [Test]
    public async Task The_inputs_have_the_definition_data_the_facts_and_the_config_of_the_block() {
        await RunEngineTests.Run(project: notes);
        var read = Read(Scope(notes, RootConfig.Find(notes)!.Folder));

        Assert.That(read.Definition, Has.Length.EqualTo(64));
        Assert.That(read.Facts.Select(f => f.Name), Has.Some.EqualTo("Notes.facts.json"));
        Assert.That(read.Configs.Select(c => c.Name), Is.EqualTo(new[] { ".umpireconfig" }));
    }

    [Test]
    public void A_change_in_the_facts_of_another_block_changes_the_inputs() {
        var root = TempFolder.Create();
        try {
            var block = Directory.CreateDirectory(Path.Combine(root, "App")).FullName;
            File.WriteAllText(Path.Combine(root, ".umpireconfig"), "");
            var facts = Directory.CreateDirectory(Path.Combine(root, "State", "Facts")).FullName;
            var other = Path.Combine(facts, "Other.facts.json");
            SafeFile.Write(other, "{\"block\":\"Other\",\"types\":[]}", touches: true);
            var before = Read(Scope(block, root)).Facts;

            SafeFile.Write(other, "{\"block\":\"Other\",\"types\":[1]}", touches: true);

            Assert.That(Read(Scope(block, root)).Facts, Is.Not.EqualTo(before));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_change_in_an_umpireconfig_file_of_the_job_changes_the_inputs_and_its_name_is_relative() {
        var root = TempFolder.Create();
        try {
            var block = Directory.CreateDirectory(Path.Combine(root, "packs", "Vsa")).FullName;
            var job = Directory.CreateDirectory(Path.Combine(root, "app")).FullName;
            var config = Path.Combine(job, ".umpireconfig");
            File.WriteAllText(config, "umpire.check.ignored_folders = \"A\"\n");
            var before = Read(Scope(block, job, config)).Configs;

            File.WriteAllText(config, "umpire.check.ignored_folders = \"B\"\n");
            var after = Read(Scope(block, job, config)).Configs;

            Assert.That(after, Is.Not.EqualTo(before));
            Assert.That(after.Select(c => c.Name), Is.EqualTo(new[] { ".umpireconfig" }));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_new_umpireconfig_file_of_an_inner_block_changes_the_inputs() {
        var root = TempFolder.Create();
        try {
            File.WriteAllText(Path.Combine(root, ".umpireconfig"), "");
            var inner = Directory.CreateDirectory(Path.Combine(root, "App", "Store")).FullName;
            var before = Read(Scope(root, root)).Configs;

            File.WriteAllText(Path.Combine(inner, ".umpireconfig"), "umpire.architecture = \"A, B\"\n");
            var after = Read(Scope(root, root)).Configs;

            Assert.That(after, Is.Not.EqualTo(before));
            Assert.That(after.Select(c => c.Name), Is.EquivalentTo(new[] { ".umpireconfig", "App/Store/.umpireconfig" }));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_change_in_a_definition_dll_a_definition_folder_or_the_umpire_version_changes_the_inputs() {
        var root = TempFolder.Create();
        try {
            var bin = Directory.CreateDirectory(Path.Combine(root, "bin")).FullName;
            var definitions = Directory.CreateDirectory(Path.Combine(root, "definitions")).FullName;
            var deps = Path.Combine(bin, "App.deps.json");
            var block = new BlockEntry(root, EntryForm.App, null, root);
            var index = new BinIndex(bin, [], []);
            File.WriteAllText(Path.Combine(definitions, "Pack.Definition.dll"), "v1");
            File.WriteAllText(deps, Deps("1.0.0"));
            var first = Inputs();

            File.WriteAllText(Path.Combine(definitions, "Pack.Definition.dll"), "v2");
            var dll = Inputs();
            File.WriteAllText(deps, Deps("2.0.0"));
            var version = Inputs();
            Directory.CreateDirectory(Path.Combine(root, "Tools", "Definition"));
            File.WriteAllText(Path.Combine(root, "Tools", "Definition", "ToolsDefinition.cs"), "class A;");
            var folder = Inputs();

            Assert.That(new[] { first, dll, version, folder }, Is.Unique);

            string Inputs() =>
                string.Join(";", StampBin.Of(block, index, root, [], [definitions])
                    .Select(input => input.Name + "=" + input.Hash));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void The_same_project_built_in_two_roots_gives_the_same_bin_inputs() {
        var props = System.Xml.Linq.XDocument.Load(Repo.Path("Directory.Build.props"));
        var pathMap = props.Descendants("PathMap").Single();
        var first = TempFolder.Create();
        var second = TempFolder.Create();
        try {
            Assert.That(BinInputs(first, pathMap), Is.EqualTo(BinInputs(second, pathMap)));
        } finally {
            TempFolder.Delete(first);
            TempFolder.Delete(second);
        }
    }

    [Test]
    public void The_engine_build_has_each_umpire_dll_next_to_the_engine() =>
        Assert.That(
            Changes.Infrastructure.EngineBuild.Id(),
            Does.Contain("Umpire.Engine.dll=").And.Contain("Umpire.Kernels.Definition.dll=")
                .And.Contain("Umpire.Architecture.dll="));

    [Test]
    public void With_no_state_folder_there_is_no_stamp_folder_and_no_root() {
        var options = new RunOptions();

        Assert.That(options.Stamps, Is.Null);
        Assert.That(options.Root, Is.Null);
        Assert.That(StampScope.NoState(notes).HasState, Is.False);
    }

    static string BinInputs(string root, System.Xml.Linq.XElement pathMap) {
        var app = Directory.CreateDirectory(Path.Combine(root, "App")).FullName;
        File.WriteAllText(
            Path.Combine(root, "Directory.Build.props"),
            $"<Project><PropertyGroup>{pathMap}</PropertyGroup></Project>");
        File.WriteAllText(Path.Combine(app, "App.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>"
            + "<TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>");
        File.WriteAllText(Path.Combine(app, "Item.cs"), "namespace App;\npublic sealed record Item(string Name);\n");
        var bin = Path.Combine(app, "out");
        Dotnet.Run(app, null, "build", "-o", bin, "-nologo").EnsureSuccess();
        var dll = new BinDll(
            Path.Combine(bin, "App.dll"), "App", false, [], [Path.Combine(app, "Item.cs")], [], [], true);
        var block = new BlockEntry(app, EntryForm.App, null, app);
        var inputs = StampBin.Of(block, new BinIndex(bin, [dll], []), root, [], []);
        return string.Join(";", inputs.Select(input => input.Name + "=" + input.Hash));
    }

    static string Deps(string version) =>
        $"{{\"libraries\":{{\"Umpire/{version}\":{{\"type\":\"package\"}}}}}}";

    static StampState Read(StampScope scope) => scope.Read(null, StampFiles.In(new JsonFiles([]), scope.Folder));

    static StampScope Scope(string block, string root, params string[] jobConfigs) {
        var state = Path.Combine(root, "State");
        return StampScope.Of(block, state, Path.Combine(state, "Stamps"), root, jobConfigs);
    }

    // A build job on Notes with the probe check, which gives a rule finding for each type.
    static async Task<ConsoleOutput> RunWithProbe(string findings) {
        var request = new BuildJobRequest(notes, AppContext.BaseDirectory, notes, ReportMode.Warn, Findings: findings);
        Module[] modules = [.. RunEngineTests.EngineModules(), new ProbeModule()];
        return ConsoleReport.Of((await EngineTestApp.Publish(request, modules)).Value);
    }
}
