using Blocks.Slices.FindBlocks;
using Facts.Infrastructure;
using Tests.Shared;

namespace Engine.Tests;

[NonParallelizable]
public sealed class SpikeRunTests {
    static readonly string spike = Repo.Path("tests", "Fixtures", "Spike");
    static readonly string alpha = Path.Combine(spike, "Alpha");
    static readonly string bravo = Path.Combine(spike, "Bravo");
    static readonly string charlie = Path.Combine(spike, "Charlie");
    static readonly string[] blocks = [alpha, bravo, charlie];

    [Test]
    public async Task One_run_at_Charlie_with_no_state_folder_reports_each_block_as_not_checked() {
        using var spikeFixture = EngineFixture.Take("Spike");

        var result = await RunEngineTests.Run(project: charlie, bin: Bin("Spike.Charlie"));

        var warnings = result.Lines.Where(line => line.Contains(": warning ", StringComparison.Ordinal)).ToList();
        Assert.That(result.Lines, Has.None.Contains(": error "), string.Join(Environment.NewLine, result.Lines));
        Assert.That(warnings, Has.Count.EqualTo(3).And.All.Contains(Umpire.CheckModel.DataCodes.NotChecked));
    }

    [Test]
    public void Charlie_uses_Alpha_and_Bravo_one_time_each() {
        using var reader = PdbSources.Reader(Bin("Spike.Charlie"));
        var index = reader.Index();

        var used = UsedBlocks.Of(charlie, [], index.Entries, index);

        Assert.That(used, Is.Unique);
        Assert.That(used.Where(blocks.Contains), Is.EquivalentTo(new[] { alpha, bravo }));
    }

    [Test]
    public async Task A_run_at_Alpha_after_the_run_at_Charlie_with_no_state_folder_reports_Alpha_as_not_checked() {
        using var spikeFixture = EngineFixture.Take("Spike");
        await RunEngineTests.Run(project: charlie, bin: Bin("Spike.Charlie"));

        var lower = await RunEngineTests.Run(project: alpha, bin: Bin("Spike.Alpha"));

        Assert.That(lower.Lines, Has.Some.Contains(Umpire.CheckModel.DataCodes.NotChecked),
            string.Join(Environment.NewLine, lower.Lines));
    }

    static string Bin(string project) => Path.Combine(spike, "artifacts", "bin", project, Repo.Configuration);
}
