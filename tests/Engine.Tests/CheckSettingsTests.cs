using Operations.Infrastructure;
using Tests.Shared;

namespace Engine.Tests;

public sealed class CheckSettingsTests {
    const string Config = """
        [umpire.check]
        references = "Scripts; Plugins/Lib"
        source_root = "."
        ignored_folders = "Cache, Temp"
        project_checks = false
        """;

    string block = null!;

    [SetUp]
    public void WriteTheConfigFile() {
        block = TempFolder.Create();
        File.WriteAllText(Path.Combine(block, ".umpireconfig"), Config);
    }

    [TearDown]
    public void DeleteTheBlock() => TempFolder.Delete(block);

    [Test]
    public void The_settings_come_from_the_config_file_with_folders_from_its_folder() {
        var settings = CheckSettings.Of(block, "", "", "", null);

        Assert.That(settings.References, Is.EqualTo(new[] { Path.Combine(block, "Scripts"), Path.Combine(block, "Plugins", "Lib") }));
        Assert.That(settings.SourceRoot, Is.EqualTo(Path.GetFullPath(block)));
        Assert.That(settings.IgnoredFolders, Is.EqualTo(new[] { "Cache", "Temp" }));
        Assert.That(settings.ProjectChecks, Is.False);
    }

    [Test]
    public void A_flag_overrides_the_config_file() {
        var other = Path.Combine(block, "Other");

        var settings = CheckSettings.Of(block, other, other, "Logs", true);

        Assert.That(settings.References, Is.EqualTo(new[] { other }));
        Assert.That(settings.SourceRoot, Is.EqualTo(other));
        Assert.That(settings.IgnoredFolders, Is.EqualTo(new[] { "Logs" }));
        Assert.That(settings.ProjectChecks, Is.True);
    }

    [Test]
    public void With_no_config_and_no_flag_the_settings_are_the_defaults() {
        File.Delete(Path.Combine(block, ".umpireconfig"));

        var settings = CheckSettings.Of(block, "", "", "", null);

        Assert.That(settings.References, Is.Empty);
        Assert.That(settings.SourceRoot, Is.Null);
        Assert.That(settings.IgnoredFolders, Is.Empty);
        Assert.That(settings.ProjectChecks, Is.True);
        Assert.That(settings.State, Is.Null);
    }

    [Test]
    public void The_state_path_key_gives_the_state_folder_and_the_flag_overrides_it() {
        File.AppendAllText(Path.Combine(block, ".umpireconfig"), "\n[umpire.state]\npath = \"../State\"\n");
        var options = new RunOptions();
        options.Apply(CheckSettings.Of(block, "", "", "", null));
        var state = Path.GetFullPath(Path.Combine(block, "..", "State"));

        options.Use("", "", "");
        Assert.That(options.State, Is.EqualTo(state));

        options.Use(Path.Combine(block, "Given"), "", "");
        Assert.That(options.State, Is.EqualTo(Path.Combine(block, "Given")));
    }
}
