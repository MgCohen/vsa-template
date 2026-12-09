namespace Engine.Tests;

using Facts.Infrastructure.Json;
using Umpire.CheckModel;
using global::Tests.Shared;

public sealed class StateRoundTripTests {
    static readonly string[] blocks = ["src/engine", "src/tooling", "tests/Fixtures/Notes"];

    public static IEnumerable<TestCaseData> FactsFiles() => Texts("State/Facts", "*.facts.json");

    public static IEnumerable<TestCaseData> DefinitionFiles() => Texts("State/Definitions", "*.definition.json");

    public static IEnumerable<TestCaseData> StampFiles() => Texts("State/Stamps", "*.stamp");

    [TestCaseSource(nameof(FactsFiles))]
    public void A_facts_file_is_the_same_text_after_a_read_and_a_write(string text) {
        var document = FactsText.Document(text);

        Assert.That(FactsText.Write(FactsWriter.Document(FactsReader.Read(document), document.Id)), Is.EqualTo(text));
    }

    [TestCaseSource(nameof(DefinitionFiles))]
    public void A_definition_file_is_the_same_text_after_a_read_and_a_write(string text) {
        var entry = Umpire.CheckModel.DefinitionFiles.Read(JsonFiles.Default, text);

        Assert.That(JsonFiles.Default.Write(entry, Umpire.CheckModel.DefinitionFiles.Lines), Is.EqualTo(text));
    }

    [Test]
    public void The_repository_has_state_files_of_each_kind() {
        Assert.That(FactsFiles(), Is.Not.Empty);
        Assert.That(DefinitionFiles(), Is.Not.Empty);
        Assert.That(StampFiles(), Is.Not.Empty);
    }

    [TestCaseSource(nameof(StampFiles))]
    public void A_stamp_file_is_the_same_text_after_a_read_and_a_write(string text) {
        Assert.That(JsonFiles.Default.Write(JsonFiles.Default.Read<StampRecord>(text)), Is.EqualTo(text));
    }

    static IEnumerable<TestCaseData> Texts(string folder, string pattern) => Files(folder, pattern)
        .Select(file => new TestCaseData(File.ReadAllText(file))
            .SetArgDisplayNames(Path.GetRelativePath(Repo.Root, file)))
        .ToList();

    static IEnumerable<string> Files(string folder, string pattern) => blocks
        .Select(block => Repo.Path([.. block.Split('/'), .. folder.Split('/')]))
        .Where(Directory.Exists)
        .SelectMany(path => Directory.GetFiles(path, pattern))
        .OrderBy(path => path, StringComparer.Ordinal);
}
