using Tests.Shared;

namespace Framework.Tests.Config;

using Umpire.Config;

public sealed class FactsPlaceTests {
    [TestCase("Umpire.Engine", null, null, "Umpire.Engine.facts.json")]
    [TestCase("Data", "net8.0", "net8.0", "Data.facts.json")]
    [TestCase("Data", "net8.0;net10.0", "net8.0", "Data.net8.0.facts.json")]
    [TestCase("Game", "net8.0-windows10.0.19041.0;net10.0", "net8.0-windows10.0.19041.0", "Game.net8.0-windows10.0.19041.0.facts.json")]
    public void The_file_name_has_the_target_only_with_two_or_more_targets(
        string assembly, string? targets, string? target, string file) =>
        Assert.That(StateLayout.FactsFileName(assembly, targets, target), Is.EqualTo(file));

    [TestCase(new[] { "App/Ui/Screen.cs", "App/Data/Store.cs" }, "App")]
    [TestCase(new[] { "App/Ui/Screen.cs" }, "App/Ui")]
    [TestCase(new[] { "App/Screen.cs", "src/packages/Umpire/build/Polyfills~/IsExternalInit.cs" }, "App")]
    [TestCase(new[] { "Screen.cs", "App/Store.cs" }, "")]
    [TestCase(new[] { "C:/Other/Screen.cs" }, "")]
    public void The_project_folder_is_the_common_folder_of_the_own_paths(string[] paths, string folder) =>
        Assert.That(FactsPaths.FolderOf(RootConfig.IgnoredIn(Path.GetTempPath()), paths), Is.EqualTo(folder));

    [Test]
    public void The_block_is_the_nearest_folder_with_a_config_up_to_the_root() {
        var root = TempFolder.Create();
        try {
            Directory.CreateDirectory(Path.Combine(root, "Packs", "Ecs", "Kernel"));
            File.WriteAllText(Path.Combine(root, ".umpireconfig"), "");
            File.WriteAllText(Path.Combine(root, "Packs", "Ecs", ".umpireconfig"), "");

            Assert.Multiple(() => {
                Assert.That(RootConfig.BlockOf(root, Path.Combine(root, "Packs", "Ecs", "Kernel")), Is.EqualTo("Packs/Ecs"));
                Assert.That(RootConfig.BlockOf(root, Path.Combine(root, "Packs")), Is.EqualTo("."));
                Assert.That(RootConfig.BlockOf(Path.Combine(root, "Packs"), Path.Combine(root, "Packs")), Is.EqualTo("."));
            });
        } finally {
            TempFolder.Delete(root);
        }
    }
}
