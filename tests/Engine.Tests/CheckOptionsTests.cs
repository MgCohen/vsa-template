using Umpire.Config;

namespace Engine.Tests;

public sealed class CheckOptionsTests {
    [Test]
    public void The_check_options_read_the_keys_of_the_check_table_in_any_case() {
        var config = UmpireConfig.Parse(
            "[umpire.check]\nMode = \"Error\"\nIGNORED_FOLDERS = \"Gen\"\nproject_checks = \"false\"\n");

        var options = CheckOptions.Of(config);

        Assert.Multiple(() => {
            Assert.That(options.Mode, Is.EqualTo("Error"));
            Assert.That(options.IgnoredFolders, Is.EqualTo("Gen"));
            Assert.That(options.References, Is.Null);
            Assert.That(options.ProjectChecks, Is.False);
        });
    }

    [Test]
    public void The_check_options_with_no_table_have_their_defaults() {
        var options = CheckOptions.Of(UmpireConfig.Empty);

        Assert.That(options, Is.EqualTo(new CheckOptions()));
    }

    [TestCase("Mode = 1", "Mode")]
    [TestCase("references = true", "references")]
    [TestCase("ignored_folders = [\"a\"]", "ignored_folders")]
    [TestCase("project_checks = 1", "project_checks")]
    [TestCase("project_checks = \"maybe\"", "project_checks")]
    public void A_check_option_with_a_value_of_the_wrong_type_names_the_key(string line, string key) {
        var error = Assert.Throws<InvalidOperationException>(() => CheckOptions.Of(UmpireConfig.Parse("[umpire.check]\n" + line)))!;

        Assert.That(error.Message, Is.EqualTo(
            $"The table [umpire.check] of the TOML text does not fit CheckOptions: The value '{key}' of CheckOptions is not valid."));
    }

    [Test]
    public void A_state_path_with_a_value_of_the_wrong_type_names_the_key() {
        var error = Assert.Throws<InvalidOperationException>(() => StatePaths.Of(UmpireConfig.Parse("[umpire.paths]\nfacts = 2\n")))!;

        Assert.That(error.Message, Is.EqualTo(
            "The table [umpire.paths] of the TOML text does not fit StatePaths: The value 'facts' of StatePaths is not valid."));
    }
}
