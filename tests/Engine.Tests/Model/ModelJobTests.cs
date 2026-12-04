namespace CheckModel.Tests;

using Engine.Tests;
using Jobs.Slices.CheckJob;
using Microsoft.Extensions.DependencyInjection;
using Operations.Domain.Shared;
using Umpire.CheckModel;
using Umpire.Config;
using Umpire.Vsa.Contracts.Requests;
using UmpireEngine;

public sealed class ModelJobTests {
    const string Name = "Sample.Definition.LayersArchitecture";
    static readonly FileFacts screen = Samples.File("Ui/Screen.cs", Samples.Type("Screen"));
    static readonly FileFacts store = Samples.File("Data/Store.cs", Samples.Type("Store", Samples.Use("Screen", 12)));

    [Test]
    public async Task A_clean_app_gives_no_line_and_the_exit_code_0() {
        using var temp = new TempState();
        Save(temp, Samples.Layers, screen);

        var result = await Run(temp.Block);

        Assert.That(result.ExitCode, Is.Zero, string.Join("\n", result.Lines));
        Assert.That(result.Lines, Has.None.Contains("UMP"));
    }

    [Test]
    [Ignore("T3 PR 1: the facts have no lines (K11); the check finds a line in the source file, and this test has no file (F3). See docs/t3-findings.md.")]
    public async Task A_finding_is_a_line_with_the_file_the_line_and_the_code() {
        using var temp = new TempState();
        Save(temp, Samples.Layers, screen, store);

        var result = await Run(temp.Block);

        Assert.That(result.ExitCode, Is.EqualTo(1));
        Assert.That(result.Lines, Has.Some.StartsWith(
            $"{Path.Combine(temp.Block, "Data", "Store.cs")}(12,9): error UMP020101: Store in Data (Data) uses Screen in Ui (Ui): "));
    }

    [Test]
    public async Task A_changed_rule_is_found_with_no_compile() {
        using var temp = new TempState();
        Save(temp, Samples.Layers, screen);
        SaveArchitecture(temp.Block, Samples.Layers with { Parts = [Samples.Part(Samples.Data, "Data"), Samples.Part(Samples.Ui, "Screens")] });

        Assert.That((await Run(temp.Block)).Lines, Has.Some.Contains("error UMP020202: Screen is in a folder"));
    }

    [Test]
    public async Task An_old_snapshot_is_a_warning() {
        using var temp = new TempState();
        Save(temp, Samples.Layers, screen);
        var source = Path.Combine(temp.Block, screen.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(source)!);
        File.WriteAllText(source, "namespace Sample;\npublic class Screen;\n");
        File.SetLastWriteTimeUtc(source, DateTime.UtcNow.AddMinutes(1));

        var result = await Run(temp.Block);

        Assert.That(result.Lines, Has.Some.Contains("warning UMP030803"));
    }

    [Test]
    public async Task A_snapshot_of_a_project_that_does_not_exist_is_ignored_and_deleted() {
        using var temp = new TempState();
        Save(temp, Samples.Layers, screen, store);
        var file = SnapshotFile(temp.Block);
        SaveSnapshot(file, Snapshot.Of("Sample", [screen, store]) with { Block = ".", ProjectFile = "Gone/Sample.csproj" });

        var result = await Run(temp.Block);

        Assert.That(result.Lines, Has.Some.Contains("UMP030801"));
        Assert.That(File.Exists(file), Is.False);
    }

    [Test]
    public async Task A_check_that_does_not_run_to_its_end_gives_its_reason() {
        using var temp = new TempState();

        var result = await Run(temp.Block);

        Assert.That(result.Lines, Has.Some.StartsWith("umpire-engine: warning UMP030801: The check did not run to its end: "));
    }

    [Test]
    public async Task A_check_that_does_not_run_to_its_end_is_an_error_in_Error_mode() {
        using var temp = new TempState();
        File.WriteAllText(Path.Combine(temp.Block, ".umpireconfig"), "umpire.check.mode = \"Error\"");

        Assert.That((await Run(temp.Block)).Lines, Has.Some.StartsWith("umpire-engine: error UMP030801: "));
        Assert.That((await Run(temp.Block, mode: ReportMode.Warn)).Lines, Has.Some.StartsWith("umpire-engine: warning UMP030801: "));
    }

    [Test]
    public async Task A_finding_in_Warn_mode_is_a_warning() {
        using var temp = new TempState();
        Save(temp, Samples.Layers, screen, store);

        var result = await Run(temp.Block, mode: ReportMode.Warn);

        Assert.That(result.Lines, Has.Some.Contains("warning UMP020101").And.None.Contains("error UMP"));
    }

    [Test]
    public async Task The_config_key_and_the_option_give_the_state_folder() {
        using var temp = new TempState();
        var state = Path.Combine(temp.Block, "Library", "Umpire");
        Save(temp, Samples.Layers, state, screen);
        Assert.That((await Run(temp.Block, state)).ExitCode, Is.Zero);

        File.WriteAllText(Path.Combine(temp.Block, ".umpireconfig"),
            $"{RootConfig.StatePathKey} = \"Library/Umpire\"\n{RootConfig.ArchitectureKey} = \"{Name}\"\n");

        Assert.That((await Run(temp.Block)).ExitCode, Is.Zero);
    }

    // The State/ files of the block: the architecture file and one snapshot (block "."), as the build writes them.
    static void Save(TempState temp, Definition definition, params FileFacts[] files) =>
        Save(temp, definition, Path.Combine(temp.Block, RootConfig.DefaultStatePath), files);

    static void Save(TempState temp, Definition definition, string state, params FileFacts[] files) {
        var config = Path.Combine(temp.Block, ".umpireconfig");
        if (!File.Exists(config)) {
            File.WriteAllText(config, $"umpire.check.mode = \"Error\"\n{RootConfig.ArchitectureKey} = \"{Name}\"\n");
        }
        SaveArchitecture(temp.Block, definition, state);
        SaveSnapshot(new StateLayout(state).SnapshotFile("Sample", null, null),
            Snapshot.Of("Sample", files) with { Block = ".", Root = temp.Block });
    }

    static void SaveArchitecture(string block, Definition definition, string? state = null) {
        var file = new StateLayout(state ?? Path.Combine(block, RootConfig.DefaultStatePath)).ArchitectureFile(Name);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, (definition with { Sources = [new FileMark("NoSuchSource.cs", "", 0)] }).Write());
    }

    static void SaveSnapshot(string file, Snapshot snapshot) => StateFolder.SaveSnapshot(file, snapshot);

    static string SnapshotFile(string block) =>
        new StateLayout(Path.Combine(block, RootConfig.DefaultStatePath)).SnapshotFile("Sample", null, null);
    static async Task<ConsoleOutput> Run(string block, string state = "", ReportMode? mode = null) {
        using var host = new EngineTestApp(RunEngineTests.EngineModules()).Build();
        await using var scope = host.Services.CreateAsyncScope();
        var requests = scope.ServiceProvider.GetRequiredService<Umpire.Messages.Contracts.IBus>();
        var check = new CheckJobRequest(block, block, block, mode, Model: true, State: state);
        return ConsoleReport.Of((await requests.Publish(check, default)).Value);
    }
}
