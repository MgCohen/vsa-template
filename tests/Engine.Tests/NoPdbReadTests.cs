using Tests.Shared;

namespace Engine.Tests;

[Parallelizable(ParallelScope.Self)]
public sealed class NoPdbReadTests {
    static readonly string[] pdbWords = ["pdb", "DebugDirectory", "CodeView", "ReadSymbols"];
    static readonly string[] skippedFolders = ["artifacts", "obj", "bin"];

    [Test]
    public void No_product_code_reads_a_pdb() {
        var found = Directory.EnumerateFiles(Repo.Path("src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !Relative(file).Split(Path.DirectorySeparatorChar).Any(skippedFolders.Contains))
            .SelectMany(file => Words(File.ReadAllText(file)).Select(word => $"{Relative(file)}: {word}"))
            .ToList();

        Assert.That(found, Is.Empty);
    }

    static IEnumerable<string> Words(string text) =>
        pdbWords.Where(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));

    static string Relative(string file) => Path.GetRelativePath(Repo.Root, file);
}
