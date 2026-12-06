namespace Engine.Tests;

using Facts.Infrastructure.Json;
using Umpire.CheckModel;
using global::Tests.Shared;

public sealed class StateRoundTripTests {
    static readonly string[] blocks = ["src/engine", "src/tooling", "tests/Fixtures/Notes"];

    public static IEnumerable<string> FactsFiles() => Files("State/Facts", "*.facts.json")
        .Concat(Directory.GetFiles(Repo.Path("src", "packages", "BundleFacts"), "*.facts.json"));

    public static IEnumerable<string> DefinitionFiles() => Files("State/Definitions", "*.definition.json");

    public static IEnumerable<string> StampFiles() => Files("State/Stamps", "*.stamp");

    [TestCaseSource(nameof(FactsFiles))]
    public void A_facts_file_is_the_same_text_after_a_read_and_a_write(string file) {
        var text = File.ReadAllText(file);

        var document = FactsText.Document(text);

        Assert.That(FactsText.Write(FactsWriter.Document(FactsReader.Read(document), document.Id)), Is.EqualTo(text));
    }

    [TestCaseSource(nameof(DefinitionFiles))]
    public void A_definition_file_is_the_same_text_after_a_read_and_a_write(string file) {
        var text = File.ReadAllText(file);
        var entry = Umpire.CheckModel.DefinitionFiles.Read(JsonFiles.Default, text);

        Assert.That(JsonFiles.Default.Write(entry), Is.EqualTo(text));
    }

    [Test]
    public void The_repository_has_state_files_of_each_kind() {
        Assert.That(FactsFiles(), Is.Not.Empty);
        Assert.That(DefinitionFiles(), Is.Not.Empty);
        Assert.That(StampFiles(), Is.Not.Empty);
    }

    [TestCaseSource(nameof(StampFiles))]
    public void A_stamp_file_is_the_same_text_after_a_read_and_a_write(string file) {
        var text = File.ReadAllText(file);

        Assert.That(JsonFiles.Default.Write(JsonFiles.Default.Read<StampRecord>(text)), Is.EqualTo(text));
    }

    static IEnumerable<string> Files(string folder, string pattern) => blocks
        .Select(block => Repo.Path([.. block.Split('/'), .. folder.Split('/')]))
        .Where(Directory.Exists)
        .SelectMany(path => Directory.GetFiles(path, pattern))
        .OrderBy(path => path, StringComparer.Ordinal);
}
