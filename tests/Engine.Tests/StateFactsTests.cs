using System.Text.Json;
using Blocks.Infrastructure;
using Tests.Shared;
using Umpire.IO;

namespace Engine.Tests;

// A Unity-like block: an IDE .csproj at the root, a Definition/ folder with an asmdef and no .csproj, and the facts files of
// the analyzer in State/Facts/.
[Parallelizable(ParallelScope.Self)]
public sealed class StateFactsTests {
    [Test]
    public void A_facts_file_with_its_root_in_the_Definition_folder_covers_the_definition_with_no_project() {
        var block = UnityBlock();
        try {
            ProjectFacts(block, "Game", block);
            Assert.That(StateFacts.Of(block).HasAny, Is.True);
            Assert.That(StateFacts.Of(block).CoversDefinition(block), Is.False);

            ProjectFacts(block, "Game.Definition", Path.Combine(block, "Definition"));

            Assert.That(StateFacts.Of(block).CoversDefinition(block), Is.True);
        } finally {
            TempFolder.Delete(block);
        }
    }

    [Test]
    public void A_facts_file_older_than_a_source_of_the_Definition_folder_does_not_cover_it() {
        var block = UnityBlock();
        try {
            ProjectFacts(block, "Game.Definition", Path.Combine(block, "Definition"));
            var facts = Path.Combine(block, "State", "Facts", "Game.Definition.facts.json");
            File.SetLastWriteTimeUtc(facts, DateTime.UtcNow.AddMinutes(-5));

            Assert.That(StateFacts.Of(block).CoversDefinition(block), Is.False);
        } finally {
            TempFolder.Delete(block);
        }
    }

    [Test]
    public void A_facts_file_of_another_block_is_not_a_facts_file_of_the_block() {
        var block = UnityBlock();
        try {
            ProjectFacts(block, "Other", Path.Combine(block, "Other"), "Other");

            Assert.That(StateFacts.Of(block).HasAny, Is.False);
        } finally {
            TempFolder.Delete(block);
        }
    }

    [Test]
    public void A_bad_facts_file_does_not_hide_the_other_facts_files() {
        var block = UnityBlock();
        try {
            ProjectFacts(block, "Game", block);
            File.WriteAllText(Path.Combine(block, "State", "Facts", "Broken.facts.json"), "{ not json");

            Assert.That(StateFacts.Of(block).Roots, Has.Count.EqualTo(1));
        } finally {
            TempFolder.Delete(block);
        }
    }

    static string UnityBlock() {
        var block = TempFolder.Create();
        File.WriteAllText(Path.Combine(block, ".umpireconfig"), "");
        File.WriteAllText(Path.Combine(block, "Game.csproj"), "<Project />");
        Directory.CreateDirectory(Path.Combine(block, "Definition"));
        File.WriteAllText(Path.Combine(block, "Definition", "GameDefinition.cs"), "class GameDefinition;");
        File.WriteAllText(Path.Combine(block, "Definition", "Game.Definition.asmdef"), "{}");
        return block;
    }

    static void ProjectFacts(string block, string project, string root, string relativeBlock = ".") {
        var folder = Directory.CreateDirectory(Path.Combine(block, "State", "Facts")).FullName;
        if (relativeBlock != ".") {
            Directory.CreateDirectory(Path.Combine(block, relativeBlock));
            File.WriteAllText(Path.Combine(block, relativeBlock, ".umpireconfig"), "");
        }
        var path = PathText.SlashOf(block, Path.Combine(root, "Type.cs"));
        var text = JsonSerializer.Serialize(new Dictionary<string, object> {
            ["version"] = 6,
            ["types"] = new[] { new Dictionary<string, object> { ["local"] = true, ["name"] = "Type", ["assembly"] = project, ["paths"] = new[] { path } } },
        });
        SafeFile.Write(Path.Combine(folder, project + ".facts.json"), text, touches: true);
    }
}
