using Tests.Shared;

namespace Engine.Tests;

[NonParallelizable]
public sealed class KeptStampsTests {
    static readonly string Notes = Repo.Path("tests", "Fixtures", "Notes");

    [Test]
    public void Dispose_writes_back_a_changed_stamp_and_a_deleted_stamp_and_removes_a_new_stamp() {
        var root = TempFolder.Create();
        try {
            var stamps = Directory.CreateDirectory(Path.Combine(root, "App", "State", "Stamps")).FullName;
            File.WriteAllText(Path.Combine(stamps, "root.stamp"), "root");
            File.WriteAllText(Path.Combine(stamps, "Versions.stamp"), "versions");
            var kept = KeptStamps.Under(root);

            File.WriteAllText(Path.Combine(stamps, "root.stamp"), "changed");
            File.Delete(Path.Combine(stamps, "Versions.stamp"));
            File.WriteAllText(Path.Combine(stamps, "new.stamp"), "new");
            var other = Directory.CreateDirectory(Path.Combine(root, "Other", "State", "Stamps")).FullName;
            File.WriteAllText(Path.Combine(other, "root.stamp"), "new");
            kept.Dispose();

            Assert.Multiple(() => {
                Assert.That(Files(stamps), Is.EqualTo(new[] { "Versions.stamp=versions", "root.stamp=root" }));
                Assert.That(Directory.Exists(other), Is.False);
            });
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public async Task An_engine_run_on_Notes_in_the_test_process_leaves_each_committed_stamp_of_Notes() {
        using var notes = EngineFixture.Take("Notes");
        var stamps = Path.Combine(Notes, "State", "Stamps");
        var before = Files(stamps);

        using (KeptStamps.Under(Notes)) {
            // An ignored folder that does not exist changes only the run input of each stamp, so the run writes other values.
            var result = await RunEngineTests.Run(project: Notes, ignoredFolders: "NoSuchFolder");
            Assert.That(result.ExitCode, Is.Zero, string.Join("\n", result.Lines));
            Assert.That(Files(stamps), Is.Not.EqualTo(before), "The run did not write the stamps, so this test proves nothing.");
        }

        Assert.That(Files(stamps), Is.EqualTo(before));
    }

    static string[] Files(string folder) =>
        [.. Directory.GetFiles(folder).Order(StringComparer.Ordinal).Select(file => Path.GetFileName(file) + "=" + File.ReadAllText(file))];
}
