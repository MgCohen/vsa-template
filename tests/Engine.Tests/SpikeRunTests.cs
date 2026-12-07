using Blocks.Slices.FindBlocks;
using Facts.Infrastructure;
using Changes.Infrastructure;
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
    public async Task One_run_at_Charlie_with_no_state_folder_reports_each_block_as_not_checked_and_writes_no_stamp() {
        DeleteStamps();

        var result = await RunEngineTests.Run(project: charlie, bin: Bin("Spike.Charlie"));

        var warnings = result.Lines.Where(line => line.Contains(": warning ", StringComparison.Ordinal)).ToList();
        Assert.That(result.Lines, Has.None.Contains(": error "), string.Join(Environment.NewLine, result.Lines));
        Assert.That(warnings, Has.Count.EqualTo(3).And.All.Contains(Umpire.CheckModel.DataCodes.NotChecked));
        Assert.That(blocks.Select(b => Stamps(b).Length), Is.EqualTo(new[] { 0, 0, 0 }));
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
    public async Task A_run_at_Alpha_after_the_run_at_Charlie_with_no_state_folder_skips_no_block() {
        DeleteStamps();
        await RunEngineTests.Run(project: charlie, bin: Bin("Spike.Charlie"));

        var lower = await RunEngineTests.Run(project: alpha, bin: Bin("Spike.Alpha"));

        Assert.That(lower.Lines, Has.None.Contains("UMP030202"), string.Join(Environment.NewLine, lower.Lines));
    }

    static string Bin(string project) => Path.Combine(spike, "artifacts", "bin", project, Configuration());

    static string Configuration() =>
        Path.GetFileName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

    static string[] Stamps(string block) => RunEngineTests.BlockStampFiles(block);

    static void DeleteStamps() {
        foreach (var block in blocks) {
            RunEngineTests.DeleteBlockStamps(block);
        }
    }
}
