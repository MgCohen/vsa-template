using System.Text.Json;
using Blocks.Infrastructure;
using Tests.Shared;

namespace Engine.Tests;

// A Unity-like block: an IDE .csproj at the root, a Definition/ folder with an asmdef and no .csproj, and the snapshots of
// the analyzer in State/Snapshots/.
public sealed class StateSnapshotsTests {
    [Test]
    public void A_snapshot_with_its_root_in_the_Definition_folder_covers_the_definition_with_no_project() {
        var block = UnityBlock();
        try {
            Snapshot(block, "Game", block);
            Assert.That(StateSnapshots.Of(block).HasAny, Is.True);
            Assert.That(StateSnapshots.Of(block).CoversDefinition(block), Is.False);

            Snapshot(block, "Game.Definition", Path.Combine(block, "Definition"));

            Assert.That(StateSnapshots.Of(block).CoversDefinition(block), Is.True);
        } finally {
            TempFolder.Delete(block);
        }
    }

    [Test]
    public void A_snapshot_older_than_a_source_of_the_Definition_folder_does_not_cover_it() {
        var block = UnityBlock();
        try {
            Snapshot(block, "Game.Definition", Path.Combine(block, "Definition"));
            var snapshot = Path.Combine(block, "State", "Snapshots", "Game.Definition.snapshot.json");
            File.SetLastWriteTimeUtc(snapshot, DateTime.UtcNow.AddMinutes(-5));

            Assert.That(StateSnapshots.Of(block).CoversDefinition(block), Is.False);
        } finally {
            TempFolder.Delete(block);
        }
    }

    [Test]
    public void A_snapshot_of_another_block_is_not_a_snapshot_of_the_block() {
        var block = UnityBlock();
        try {
            Snapshot(block, "Other", Path.Combine(block, "Other"), "Other");

            Assert.That(StateSnapshots.Of(block).HasAny, Is.False);
        } finally {
            TempFolder.Delete(block);
        }
    }

    static string UnityBlock() {
        var block = TempFolder.Create();
        File.WriteAllText(Path.Combine(block, ".umpireconfig"), "");
        File.WriteAllText(Path.Combine(block, "Game.csproj"), "<Project />");
        Directory.CreateDirectory(Path.Combine(block, "Definition"));
        File.WriteAllText(Path.Combine(block, "Definition", "GameArchitecture.cs"), "class GameArchitecture;");
        File.WriteAllText(Path.Combine(block, "Definition", "Game.Definition.asmdef"), "{}");
        return block;
    }

    static void Snapshot(string block, string project, string root, string relativeBlock = ".") {
        var folder = Directory.CreateDirectory(Path.Combine(block, "State", "Snapshots")).FullName;
        var text = JsonSerializer.Serialize(new Dictionary<string, object> {
            ["format"] = 4, ["project"] = project, ["files"] = Array.Empty<object>(), ["root"] = root, ["block"] = relativeBlock,
        });
        File.WriteAllText(Path.Combine(folder, project + ".snapshot.json"), text);
    }
}
