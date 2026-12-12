using Tests.Shared;

namespace Framework.Tests.Config;

using Umpire.Config;
using Umpire.IO;

public sealed class RepositoryConfigTests {
    static readonly Dictionary<string, Dictionary<string, string>> expected = new() {
        ["src/architecture/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/check/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/engine/Versions/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/framework/Components/Messages/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/framework/Hosts/Console/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/framework/Hosts/Web/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/framework/Kernel/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/libraries/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/libraries/Config/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/libraries/Types/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/tooling/Files/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/engine/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/framework/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/packs/Vsa/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["tests/Fixtures/Blocks/App/Tools/.umpireconfig"] = new() {
            ["umpire.architecture"] = "Umpire.Vsa.Definition.VsaDefinition, Umpire.Vsa.Definition",
        },
        ["tests/Fixtures/Built/OneLine/.umpireconfig"] = new() { ["umpire.UMP010101.max"] = "60" },
        ["tests/Fixtures/Built/Shop/.umpireconfig"] = [],
        ["tests/Fixtures/Notes/.umpireconfig"] = [],
        ["src/tooling/.umpireconfig"] = new() { ["umpire.check.mode"] = "Error" },
        ["src/tooling/Templates/.umpireconfig"] = [],
        ["src/tooling/Templates/App/Packs/SamplePack/.umpireconfig"] = [],
    };

    [Test]
    public void Each_umpireconfig_file_of_the_repository_has_its_expected_values() =>
        Assert.That(Files(), Is.EquivalentTo(expected.Keys));

    [TestCaseSource(nameof(Files))]
    public void The_reader_gives_the_values_of_the_file(string file) =>
        Assert.That(UmpireConfig.In(Path.GetDirectoryName(Repo.Path(file))).Values()
            .ToDictionary(pair => pair.Key, pair => pair.Value), Is.EqualTo(expected[file]));

    static IEnumerable<string> Files() =>
        Directory.EnumerateFiles(Repo.Root, UmpireConfig.FileName, SearchOption.AllDirectories)
            .Select(file => PathText.SlashOf(Repo.Root, file))
            .Where(file => !IgnoredFolders.Default.Contains(file))
            .Order(StringComparer.Ordinal);
}
