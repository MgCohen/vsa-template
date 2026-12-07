using Facts.Infrastructure.Json;
using Tests.Shared;
using Umpire.CheckModel;

namespace Engine.Tests;

public sealed class BlockStampTests {
    static readonly string pack = Repo.Path("src", "packs", "Vsa");

    [Test]
    public async Task A_second_run_skips_a_block_that_did_not_change_and_a_used_block_with_no_facts_file_gets_no_stamp() {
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

            StampFiles.Write(In(scope), new StampRecord(scope.Path, "one"));
            StampFiles.Write(In(scope), new StampRecord(scope.Path, "two"));

            var files = Directory.GetFiles(Stamps(root, ""));
            Assert.That(files.Select(Path.GetFileName), Is.EqualTo(new[] { "src.engine.stamp" }));
            Assert.That(
                File.ReadAllText(files[0]), Is.EqualTo("{\n  \"value\": \"two\",\n  \"id\": \"src/engine\"\n}\n"));
            Assert.That(StampFiles.Read(In(scope), "src/engine")?.Value, Is.EqualTo("two"));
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
            StampFiles.Write(In(kept), new StampRecord(kept.Path, "value"));
            StampFiles.Write(In(gone), new StampRecord(gone.Path, "value"));
            Directory.Delete(Path.Combine(root, "Gone"));

            var removed = StampFiles.Clean(In(kept), root);

            Assert.That(removed, Is.EqualTo(new[] { gone.File }));
            Assert.That(File.Exists(kept.File), Is.True);
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void The_clean_step_deletes_an_old_stamp_and_a_bad_stamp_and_keeps_a_locked_stamp() {
        var root = TempFolder.Create();
        try {
            var scope = Scope(root, root);
            var locked = Scope(root, Directory.CreateDirectory(Path.Combine(root, "Locked")).FullName);
            StampFiles.Write(In(scope), new StampRecord(scope.Path, "value"));
            var old = Path.Combine(scope.Folder, "old.stamp");
            var bad = Path.Combine(scope.Folder, "bad.stamp");
            File.WriteAllText(old, "{\"path\":\"old\",\"value\":\"one\"}");
            File.WriteAllText(bad, "{");
            var file = StampFiles.Write(In(locked), new StampRecord(locked.Path, "value"));
            Directory.Delete(Path.Combine(root, "Locked"));
            using var open = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);

            var removed = StampFiles.Clean(In(scope), root);

            // Only Windows stops the delete of an open file. On Linux and macOS the clean step also deletes the locked stamp.
            string[] expected = OperatingSystem.IsWindows() ? ["bad.stamp", "old.stamp"] : ["bad.stamp", "Locked.stamp", "old.stamp"];
            Assert.That(removed.Select(Path.GetFileName).Order(StringComparer.Ordinal), Is.EqualTo(expected.Order(StringComparer.Ordinal)));
            Assert.That(File.Exists(scope.File) && File.Exists(file) == OperatingSystem.IsWindows(), Is.True);
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_stamp_that_cannot_be_read_is_no_stamp() {
        var root = TempFolder.Create();
        try {
            var scope = Scope(root, root);
            var file = StampFiles.Write(In(scope), new StampRecord(scope.Path, "value"));
            using var locked = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            Assert.That(StampFiles.Read(In(scope), scope.Path), Is.Null);
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_dot_in_a_folder_name_and_a_slash_give_two_stamp_names() {
        var dotted = StampFiles.FileName("src/Umpire.Vsa");
        var nested = StampFiles.FileName("src/Umpire/Vsa");

        Assert.That(nested, Is.EqualTo("src.Umpire.Vsa.stamp"));
        Assert.That(dotted, Is.Not.EqualTo(nested));
        Assert.That(dotted, Does.StartWith("src.Umpire.Vsa-").And.EndWith(".stamp"));
    }

    [TestCase("D:/Work/App")]
    [TestCase("../packs/Vsa")]
    [TestCase("root")]
    public void A_path_outside_the_root_or_named_root_gives_a_plain_file_name_that_is_not_root_stamp(string path) {
        var name = StampFiles.FileName(path);

        Assert.That(name, Does.Not.Contain(":").And.Not.Contain("/").And.Not.Contain("\\"));
        Assert.That(name, Is.Not.EqualTo("root.stamp"));
        Assert.That(name, Does.EndWith(StampFiles.Extension));
    }

    [Test]
    public void A_used_block_with_its_own_root_config_gets_the_path_from_the_root_of_the_job() {
        var top = TempFolder.Create();
        try {
            var root = Directory.CreateDirectory(Path.Combine(top, "app")).FullName;
            var used = Directory.CreateDirectory(Path.Combine(top, "packs", "Vsa")).FullName;
            File.WriteAllText(Path.Combine(root, ".umpireconfig"), "");
            File.WriteAllText(Path.Combine(used, ".umpireconfig"), "");
            var scope = Scope(root, used);
            StampFiles.Write(In(scope), new StampRecord(scope.Path, "value"));

            var removed = StampFiles.Clean(In(scope), scope.Root);

            Assert.That(scope.Path, Is.EqualTo("../packs/Vsa"));
            Assert.That(Path.GetFileName(scope.File), Is.Not.EqualTo("root.stamp"));
            Assert.That(removed, Is.Empty);
        } finally {
            TempFolder.Delete(top);
        }
    }

    static JsonFileRepository<StampRecord, string> In(StampScope scope) =>
        StampFiles.In(new JsonFiles([]), scope.Folder);

    static StampScope Scope(string root, string block) =>
        StampScope.Of(block, Path.Combine(root, "State"), Stamps(root, ""), root, []);

    static string Stamps(string root, string name) => Path.Combine(root, "State", "Stamps", name);

    static string[] Stamps(string block) => RunEngineTests.BlockStampFiles(block);

    static void Delete(string block) => RunEngineTests.DeleteBlockStamps(block);
}
