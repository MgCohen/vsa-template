using Tests.Shared;

namespace Engine.Tests;

[Parallelizable(ParallelScope.Self)]
public sealed class DefinitionFindingTests {
    static readonly string Blocks = Repo.Path("tests", "Fixtures", "Blocks");
    string withoutBlocks = null!;
    string withoutAlpha = null!;
    IDisposable? blocksStamps;

    [OneTimeSetUp]
    public void CopyTheBins() {
        withoutBlocks = CopyTheBinWithout("Blocks.Definition");
        withoutAlpha = CopyTheBinWithout("Alpha.Definition");
    }

    [OneTimeTearDown]
    public void DeleteTheBins() {
        TempFolder.Delete(withoutBlocks);
        TempFolder.Delete(withoutAlpha);
    }

    [SetUp]
    public void Create() {
        blocksStamps = EngineFixture.Take("Blocks");
        foreach (var block in Directory.GetDirectories(Blocks, "*", SearchOption.AllDirectories).Prepend(Blocks)) {
            RunEngineTests.DeleteBlockStamps(block);
        }
    }

    [TearDown]
    public void Delete() => blocksStamps?.Dispose();

    [Test]
    public async Task A_definition_that_is_not_in_the_bin_gives_UMP030512() {
        var result = await RunEngineTests.Run(project: Blocks, bin: withoutBlocks);

        Assert.That(result.Lines, Has.Some.Contains("UMP030512"), string.Join(Environment.NewLine, result.Lines));
    }

    [Test]
    public async Task An_ignored_definition_folder_gives_no_UMP030512() {
        var result = await RunEngineTests.Run(project: Blocks, bin: withoutBlocks, ignoredFolders: "Definition");

        Assert.That(result.Lines, Has.None.Contains("UMP030512").And.None.Contains("UMP030308"),
            string.Join(Environment.NewLine, result.Lines));
        Assert.That(result.Lines, Has.One.Contains("UMP030514: ").And.Contains("Definition"));
    }

    [Test]
    public async Task A_definition_that_no_build_loads_gives_the_warning_UMP030513() {
        var folder = Path.Combine(Blocks, "App", "Packs", "Alpha", "Definition");
        var result = await RunEngineTests.Run(project: Blocks, bin: withoutAlpha);

        Assert.That(result.Lines, Has.One.StartsWith(folder).And.Contains("warning UMP030513"),
            string.Join(Environment.NewLine, result.Lines));
    }

    [Test]
    public async Task An_ignored_definition_that_no_build_loads_gives_no_UMP030513() {
        var result = await RunEngineTests.Run(
            project: Blocks, bin: withoutAlpha, ignoredFolders: "App/Packs/Alpha/Definition");

        Assert.That(result.Lines, Has.None.Contains("UMP030513"), string.Join(Environment.NewLine, result.Lines));
    }

    [Test]
    public async Task A_definition_that_the_build_loads_gives_no_UMP030513() {
        var result = await RunEngineTests.Run(project: Blocks);

        Assert.That(result.Lines, Has.None.Contains("UMP030513"), string.Join(Environment.NewLine, result.Lines));
    }

    static string CopyTheBinWithout(string assembly) {
        var bin = TempFolder.Create();
        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory)
            .Where(file => !Path.GetFileName(file).StartsWith($"{assembly}.", StringComparison.Ordinal))) {
            File.Copy(file, Path.Combine(bin, Path.GetFileName(file)));
        }
        return bin;
    }
}
