using Changes.Domain.Shared;
using Operations.Domain.Shared;
using Tests.Shared;
using Umpire.CheckModel;

namespace Engine.Tests;

[NonParallelizable]
public sealed class ChangesTests {
    static readonly string notes = Repo.Path("tests", "Fixtures", "Notes");
    static readonly StampInputs inputs = new(
        "engine", "definition", [new StampText("A.snapshot.json", "facts")], [new StampText(".umpireconfig", "config")],
        "App");

    [SetUp]
    public void Delete() => RunEngineTests.DeleteBlockStamps(notes);

    [Test]
    public async Task A_check_with_no_finding_writes_the_root_stamp_with_the_path_of_the_folder() {
        var result = await RunEngineTests.Run(project: notes);

        Assert.That(result.ExitCode, Is.Zero, string.Join("\n", result.Lines));
        var stamp = RunEngineTests.BlockStampFiles(notes).Single(file => Path.GetFileName(file) == "root.stamp");
        Assert.That(StampFiles.Read(stamp)?.Path, Is.EqualTo("."));
    }

    [Test]
    public async Task Another_mode_does_not_stop_the_skip() {
        await RunEngineTests.Run(project: notes, mode: ReportMode.Error);

        var result = await RunEngineTests.Run(project: notes, mode: ReportMode.Warn);

        Assert.That(result.Lines, Has.Some.Contains("UMP030202").And.Contains(notes), string.Join("\n", result.Lines));
    }

    [Test]
    public void The_same_inputs_give_the_same_value() =>
        Assert.That((inputs with { }).Value(), Is.EqualTo(inputs.Value()));

    [Test]
    public void A_change_of_each_input_changes_the_value() {
        string[] values = [
            inputs.Value(),
            (inputs with { Engine = "other" }).Value(),
            (inputs with { Definition = "other" }).Value(),
            (inputs with { Facts = [new StampText("A.snapshot.json", "other")] }).Value(),
            (inputs with { Configs = [new StampText(".umpireconfig", "other")] }).Value(),
            (inputs with { Target = "Definition: Other" }).Value(),
        ];

        Assert.That(values, Is.Unique);
    }

    [Test]
    public void The_line_ends_of_a_file_do_not_change_the_value() =>
        Assert.That(
            (inputs with { Definition = "a\r\nb" }).Value(), Is.EqualTo((inputs with { Definition = "a\nb" }).Value()));

    [Test]
    public async Task The_inputs_have_the_definition_data_the_facts_and_the_config_of_the_block() {
        await RunEngineTests.Run(project: notes);

        var state = Scope(notes).Read(null);

        Assert.That(state.Definition, Does.Contain("\"version\""));
        Assert.That(state.Facts.Select(f => f.Name), Has.Some.EqualTo("Notes.snapshot.json"));
        Assert.That(state.Configs.Select(c => c.Name), Is.EqualTo(new[] { ".umpireconfig" }));
    }

    [Test]
    public void A_change_in_the_umpireconfig_file_changes_the_inputs() {
        var block = TempFolder.Create();
        try {
            var config = Path.Combine(block, ".umpireconfig");
            File.WriteAllText(config, "umpire.check.mode = \"Warn\"\n");
            var before = Scope(block).Read(null).Configs;

            File.WriteAllText(config, "umpire.check.mode = \"Error\"\n");

            Assert.That(Scope(block).Read(null).Configs.Single().Text, Is.Not.EqualTo(before.Single().Text));
        } finally {
            TempFolder.Delete(block);
        }
    }

    static StampScope Scope(string block) {
        var state = Umpire.Config.RootConfig.StateFolderOf(block, null);
        return StampScope.Of(block, state, Path.Combine(state ?? block, "Stamps"));
    }
}
