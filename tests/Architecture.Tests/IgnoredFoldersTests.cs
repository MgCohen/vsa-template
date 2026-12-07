namespace EngineCore.Tests;

using Umpire.Config;
using Umpire.IO;

public sealed class IgnoredFoldersTests {
    [TestCase("Src/obj/Debug/X.cs")]
    [TestCase("Src/bin/X.cs")]
    [TestCase(@"Src\obj\X.cs")]
    public void A_file_in_an_obj_or_bin_folder_is_build_output(string path) {
        Assert.That(IgnoredFolders.IsInBuildOutput(path), Is.True);
    }

    [TestCase("Src/Objects/X.cs")]
    [TestCase("Src/binders/X.cs")]
    [TestCase("Src/obj")]
    public void A_file_outside_an_obj_or_bin_folder_is_not_build_output(string path) {
        Assert.That(IgnoredFolders.IsInBuildOutput(path), Is.False);
    }

    [TestCase("bin")]
    [TestCase("OBJ")]
    [TestCase(".git")]
    [TestCase("artifacts~")]
    [TestCase("artifacts")]
    public void A_build_output_folder_a_dot_folder_and_a_tilde_folder_are_ignored(string folder) {
        Assert.That(IgnoredFolders.Default.IsName(folder), Is.True);
    }

    [TestCase("Src")]
    [TestCase("binders")]
    public void A_source_folder_is_not_ignored(string folder) {
        Assert.That(IgnoredFolders.Default.IsName(folder), Is.False);
    }

    [Test]
    public void The_folder_name_ignores_case() {
        Assert.That(IgnoredFolders.IsInBuildOutput("Src/OBJ/X.cs"), Is.True);
    }

    [Test]
    public void A_configured_artifacts_folder_replaces_the_default_name() {
        var ignored = new IgnoredFolders("out");
        Assert.That(ignored.Contains("out/Shop/X.cs"), Is.True);
        Assert.That(ignored.Contains("artifacts/Shop/X.cs"), Is.False);
    }

    [Test]
    public void The_root_config_sets_the_artifacts_folder() {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
        try {
            File.WriteAllText(Path.Combine(root, ".umpireconfig"), "[umpire.paths]\nartifacts = \"build/out\"\n");
            var ignored = RootConfig.IgnoredIn(Directory.CreateDirectory(Path.Combine(root, "Shop")).FullName);
            Assert.That(ignored.IsName("out"), Is.True);
            Assert.That(ignored.IsName("artifacts"), Is.False);
        } finally {
            Directory.Delete(root, true);
        }
    }

    [TestCase("Src/.hidden/X.cs")]
    [TestCase(@"Src\Samples~\X.cs")]
    [TestCase("Src/obj/X.cs")]
    public void A_file_in_an_ignored_folder_is_ignored(string path) {
        Assert.That(IgnoredFolders.Default.Contains(path), Is.True);
    }
}
