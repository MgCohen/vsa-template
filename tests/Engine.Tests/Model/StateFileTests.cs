namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class StateFileTests {
    [Test]
    public void A_failed_write_leaves_no_temporary_file() {
        using var temp = new TempState();
        var file = temp.State.SnapshotFile("Sample");
        Directory.CreateDirectory(file);

        Assert.That(() => temp.State.Save(Snapshot.Of("Sample", [Samples.File("Ui/Screen.cs")])),
            Throws.InstanceOf<UnauthorizedAccessException>().Or.InstanceOf<IOException>());
        Assert.That(Directory.GetFiles(Path.GetDirectoryName(file)!), Is.Empty);
    }

    [Test]
    public void A_snapshot_with_the_same_facts_is_not_written_again() {
        using var temp = new TempState();
        var first = Snapshot.Of("Sample", [Samples.File("Ui/Screen.cs", Samples.Type("Screen"))]);

        Assert.Multiple(() => {
            Assert.That(temp.State.Save(first), Is.True);
            Assert.That(temp.State.Save(first), Is.False);
            Assert.That(temp.State.Save(first with { Files = [] }), Is.True);
        });
    }

    [Test]
    public void Many_writers_of_one_snapshot_leave_one_valid_file() {
        using var temp = new TempState();

        Parallel.For(0, 8, i => temp.State.Save(Snapshot.Of("Sample", [Samples.File($"Ui/Screen{i}.cs", Samples.Type("Screen"))])));

        var file = temp.State.SnapshotFile("Sample");
        Assert.That(Directory.GetFiles(Path.GetDirectoryName(file)!).Where(f => f.EndsWith(".snapshot.json", StringComparison.Ordinal)),
            Has.Exactly(1).Items);
        Assert.That(SnapshotText.Read(File.ReadAllText(file)).Files, Has.Count.EqualTo(1));
    }

    [TestCase("architecture")]
    [TestCase("snapshot")]
    public void A_reader_waits_for_a_writer(string name) {
        using var temp = new TempState();
        temp.Save(Samples.Layers);
        var file = name == "architecture" ? temp.State.Layout.ArchitectureFile(TempState.Architecture) : temp.State.SnapshotFile("Sample");
        var writer = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        File.SetLastWriteTimeUtc(writer.SafeFileHandle, DateTime.UtcNow.AddSeconds(1));
        _ = Task.Delay(200).ContinueWith(_ => writer.Dispose(), TaskScheduler.Default);

        var app = temp.Load();

        Assert.That(app.Problems, Is.Empty);
    }
}
