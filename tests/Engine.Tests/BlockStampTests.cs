using Tests.Shared;
using Umpire.CheckModel;

namespace Engine.Tests;

public sealed class BlockStampTests {
    static readonly string pack = Repo.Path("src", "packs", "Vsa");

    [Test]
    public async Task A_second_run_skips_a_block_that_did_not_change_and_a_used_block_with_no_snapshot_gets_no_stamp() {
        var engine = Repo.Path("src", "engine");
        Delete(engine);
        Delete(pack);

        var first = await RunEngineTests.Run(project: engine);
        var second = await RunEngineTests.Run(project: engine);

        Assert.That(first.Lines, Has.None.Contains(": error "), string.Join(Environment.NewLine, first.Lines));
        Assert.That(Stamps(engine), Is.Not.Empty);
        Assert.That(Stamps(pack), Is.Empty);
        Assert.That(
            second.Lines, Has.Some.Contains("UMP030202").And.Contains(engine),
            string.Join(Environment.NewLine, second.Lines));
    }

    [Test]
    public async Task A_block_with_an_error_gets_no_stamp() {
        var app = Repo.Path("tests", "Fixtures", "TwoApps");
        Delete(app);

        var result = await RunEngineTests.Run(block: app);

        Assert.That(result.ExitCode, Is.EqualTo(1));
        Assert.That(Stamps(app), Is.Empty);
    }

    [Test]
    public void Two_writes_give_one_file_with_a_name_from_the_folder_path() {
        var root = TempFolder.Create();
        try {
            var block = Directory.CreateDirectory(Path.Combine(root, "src", "engine")).FullName;
            var scope = Scope(root, block);

            StampFiles.Write(scope.File, new StampRecord(scope.Path, "one"));
            StampFiles.Write(scope.File, new StampRecord(scope.Path, "two"));

            var files = Directory.GetFiles(Stamps(root, ""));
            Assert.That(files.Select(Path.GetFileName), Is.EqualTo(new[] { "src.engine.stamp" }));
            Assert.That(
                File.ReadAllText(files[0]), Is.EqualTo("{\n  \"path\":\"src/engine\",\n  \"value\":\"two\"\n}\n"));
            Assert.That(StampFiles.Read(files[0]), Is.EqualTo(new StampRecord("src/engine", "two")));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void The_stamp_of_the_root_folder_is_root_stamp() {
        var root = TempFolder.Create();
        try {
            var scope = Scope(root, root);

            Assert.That(scope.Path, Is.EqualTo("."));
            Assert.That(Path.GetFileName(scope.File), Is.EqualTo("root.stamp"));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void The_clean_step_deletes_the_stamp_of_a_folder_that_does_not_exist() {
        var root = TempFolder.Create();
        try {
            var kept = Scope(root, Directory.CreateDirectory(Path.Combine(root, "Kept")).FullName);
            var gone = Scope(root, Directory.CreateDirectory(Path.Combine(root, "Gone")).FullName);
            StampFiles.Write(kept.File, new StampRecord(kept.Path, "value"));
            StampFiles.Write(gone.File, new StampRecord(gone.Path, "value"));
            Directory.Delete(Path.Combine(root, "Gone"));

            var removed = StampFiles.Clean(kept.Folder, root);

            Assert.That(removed, Is.EqualTo(new[] { gone.File }));
            Assert.That(File.Exists(kept.File), Is.True);
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_stamp_that_cannot_be_read_is_no_stamp() {
        var root = TempFolder.Create();
        try {
            var scope = Scope(root, root);
            var file = StampFiles.Write(scope.File, new StampRecord(scope.Path, "value"));
            using var locked = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            Assert.That(StampFiles.Read(file), Is.Null);
        } finally {
            TempFolder.Delete(root);
        }
    }

    static StampScope Scope(string root, string block) =>
        StampScope.Of(block, Path.Combine(root, "State"), Stamps(root, ""));

    static string Stamps(string root, string name) => Path.Combine(root, "State", "Stamps", name);

    static string[] Stamps(string block) => RunEngineTests.BlockStampFiles(block);

    static void Delete(string block) => RunEngineTests.DeleteBlockStamps(block);
}
