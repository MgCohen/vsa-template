using Tests.Shared;

namespace Framework.Tests.Config;

using Umpire.Config;

public sealed class StateConfigTests {
    string root = null!;

    [SetUp]
    public void MakeTheFolders() => root = TempFolder.Create();

    [TearDown]
    public void DeleteTheFolders() => TempFolder.Delete(root);

    [Test]
    public void With_no_key_the_root_config_is_the_topmost_file_and_the_state_is_State_next_to_it() {
        var inner = Write(Path.Combine(root, "Outer", "Inner"), "umpire.check.mode = \"Error\"");
        Write(Path.Combine(root, "Outer"), "");

        var config = RootConfig.Find(inner)!;

        Assert.That(config.Folder, Is.EqualTo(Path.Combine(root, "Outer")));
        Assert.That(config.SetsStatePath, Is.False);
        Assert.That(config.StateFolder, Is.EqualTo(Path.Combine(root, "Outer", "State")));
    }

    [Test]
    public void The_first_file_upward_that_sets_the_key_is_the_root_config() {
        var inner = Write(Path.Combine(root, "Outer", "Inner"), "");
        Write(Path.Combine(root, "Outer"), "umpire.paths.state = \"Saved\"");
        Write(root, "umpire.paths.state = \"Top\"");

        var config = RootConfig.Find(inner)!;

        Assert.That(config.Folder, Is.EqualTo(Path.Combine(root, "Outer")));
        Assert.That(config.StateFolder, Is.EqualTo(Path.Combine(root, "Outer", "Saved")));
    }

    [Test]
    public void A_relative_state_path_starts_at_the_folder_of_its_config_file() {
        var settings = Write(Path.Combine(root, "Game", "ProjectSettings"), "umpire.paths.state = \"../State\"");

        Assert.That(RootConfig.Find(settings)!.StateFolder, Is.EqualTo(Path.Combine(root, "Game", "State")));
    }

    [Test]
    public void The_state_flag_overrides_the_key() {
        var block = Write(root, "umpire.paths.state = \"Saved\"");
        var flag = Path.Combine(root, "Given");

        Assert.That(RootConfig.StateFolderOf(block, flag), Is.EqualTo(flag));
        Assert.That(RootConfig.StateFolderOf(block, ""), Is.EqualTo(Path.Combine(root, "Saved")));
    }

    [Test]
    public void With_no_config_file_and_no_flag_there_is_no_state_folder() =>
        Assert.That(RootConfig.StateFolderOf(root, null), Is.Null);

    [Test]
    public void The_architecture_comes_from_its_config_file() {
        var settings = Write(Path.Combine(root, "Game"), "umpire.architecture = \"Game.Definition.GameArchitecture\"");

        Assert.That(RootConfig.ArchitectureOf(UmpireConfig.In(settings)), Is.EqualTo("Game.Definition.GameArchitecture"));
    }

    [Test]
    public void The_nearest_config_comes_from_a_search_up_from_the_source_folders() {
        var config = Write(Path.Combine(root, "Game"), "");
        var sources = new[] { Path.Combine(root, "Game", "Assets", "App", "Features"), Path.Combine(root, "Game", "Assets", "Definition") };

        Assert.That(RootConfig.NearestFile(sources), Is.EqualTo(Path.Combine(root, "Game", ".umpireconfig")));
    }

    [Test]
    public void The_layout_has_one_folder_for_each_kind_of_file() {
        var state = Path.Combine(root, "State");
        var layout = new StateLayout(state);

        Assert.That(layout.ArchitectureFile("Notes.Definition.NotesArchitecture"),
            Is.EqualTo(Path.Combine(state, "Architectures", "Notes.Definition.NotesArchitecture.architecture.json")));
        Assert.That(layout.SnapshotFile("Notes", null, null),
            Is.EqualTo(Path.Combine(state, "Snapshots", "Notes.snapshot.json")));
        Assert.That(layout.Stamps, Is.EqualTo(Path.Combine(state, "Stamps")));
    }

    [TestCase(null, null, "Notes.snapshot.json")]
    [TestCase("", "net10.0", "Notes.snapshot.json")]
    [TestCase("net10.0", "net10.0", "Notes.snapshot.json")]
    [TestCase("net8.0;net10.0", "net10.0", "Notes.net10.0.snapshot.json")]
    [TestCase(" net8.0 ; net10.0 ;", "net8.0", "Notes.net8.0.snapshot.json")]
    public void The_snapshot_name_has_the_target_framework_only_with_two_or_more(
        string? targetFrameworks, string? targetFramework, string name) =>
        Assert.That(StateLayout.SnapshotFileName("Notes", targetFrameworks, targetFramework), Is.EqualTo(name));

    static string Write(string folder, string text) {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, UmpireConfig.FileName), text);
        return folder;
    }
}
