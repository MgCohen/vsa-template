namespace Framework.Tests.Config;

using global::Tests.Shared;
using Umpire.Config;

public sealed class StatePathsTests {
    [Test]
    public void The_paths_have_the_default_state_folders() {
        var paths = StatePaths.Of(UmpireConfig.Empty);

        Assert.Multiple(() => {
            Assert.That(paths.State, Is.EqualTo("State"));
            Assert.That(paths.Facts, Is.EqualTo("Facts"));
            Assert.That(paths.Definitions, Is.EqualTo("Definitions"));
            Assert.That(paths.Stamps, Is.EqualTo("Stamps"));
        });
    }

    [Test]
    public void The_umpire_paths_table_sets_the_folders_and_the_files_in_them() {
        var config = UmpireConfig.Parse("[umpire.paths]\nfacts = \"Out/Facts\"\nstamps = \"Marks\"\n");
        var folder = Path.GetFullPath("S");
        var layout = new StateLayout(folder, StatePaths.Of(config));

        Assert.Multiple(() => {
            Assert.That(layout.Facts, Is.EqualTo(Path.Combine(folder, "Out", "Facts")));
            Assert.That(layout.Stamps, Is.EqualTo(Path.Combine(folder, "Marks")));
            Assert.That(layout.Definitions, Is.EqualTo(Path.Combine(folder, "Definitions")));
            Assert.That(layout.FactsFile("Data", null, null), Is.EqualTo(Path.Combine(folder, "Out", "Facts", "Data.facts.json")));
            Assert.That(layout.DefinitionFile("Ns.App"), Is.EqualTo(Path.Combine(folder, "Definitions", "Ns.App.definition.json")));
        });
    }

    [Test]
    public void The_layout_of_a_state_folder_takes_the_paths_of_its_root_config() {
        var root = TempFolder.Create();
        try {
            File.WriteAllText(Path.Combine(root, UmpireConfig.FileName), "[umpire.paths]\nfacts = \"Out\"\n");
            var state = Path.Combine(root, RootConfig.DefaultStatePath);

            Assert.Multiple(() => {
                Assert.That(StateLayout.For(state).Facts, Is.EqualTo(Path.Combine(Path.GetFullPath(state), "Out")));
                Assert.That(StateLayout.For(Path.Combine(root, "Other")).Facts, Does.EndWith(StateLayout.FactsFolder));
            });
        } finally {
            TempFolder.Delete(root);
        }
    }
}
