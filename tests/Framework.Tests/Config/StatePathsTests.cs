namespace Framework.Tests.Config;

using Umpire.Config;

public sealed class StatePathsTests {
    [Test]
    public void The_paths_have_the_default_state_layout() {
        var paths = StatePaths.Of(UmpireConfig.Empty);

        Assert.Multiple(() => {
            Assert.That(paths.State, Is.EqualTo("State"));
            Assert.That(paths.Facts, Is.EqualTo("Facts/{value}.facts.json"));
            Assert.That(paths.Definitions, Is.EqualTo("Definitions/{value}.definition.json"));
            Assert.That(paths.Stamps, Is.EqualTo("Stamps/{value}.stamp"));
        });
    }

    [Test]
    public void The_umpire_paths_table_sets_the_paths() {
        var config = UmpireConfig.Parse(
            "[umpire.paths]\nfacts = \"Out/Facts/{value}.json\"\nstamps = \"Marks/{value}.mark\"\n");
        var folder = Path.GetFullPath("S");
        var layout = new StateLayout(folder, StatePaths.Of(config));

        Assert.Multiple(() => {
            Assert.That(layout.Facts, Is.EqualTo(Path.Combine(folder, "Out", "Facts")));
            Assert.That(layout.Stamps, Is.EqualTo(Path.Combine(folder, "Marks")));
            Assert.That(layout.Definitions, Is.EqualTo(Path.Combine(folder, "Definitions")));
        });
    }

    [Test]
    public void The_value_pattern_gives_the_file_name_and_the_search() {
        const string Pattern = "Stamps/{value}.stamp";

        Assert.Multiple(() => {
            Assert.That(StatePaths.FileOf(Pattern, "src.engine"), Is.EqualTo("src.engine.stamp"));
            Assert.That(StatePaths.SearchOf(Pattern), Is.EqualTo("*.stamp"));
            Assert.That(StatePaths.FolderOf(Pattern), Is.EqualTo("Stamps"));
        });
    }
}
