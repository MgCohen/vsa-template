namespace Engine.Tests;

using Facts.Infrastructure.Json;
using global::Tests.Shared;
using Umpire.CheckModel;
using Umpire.Config;

public sealed class JsonFileRepositoryTests {
    const string Pattern = StatePaths.Value + StateLayout.StampExtension;

    [Test]
    public async Task A_saved_entity_reads_back_with_its_id_and_value() {
        var folder = TempFolder.Create();
        try {
            var files = In(folder);
            files.Add(new StampRecord("src/engine", "one"));
            await files.SaveChangesAsync(CancellationToken.None);

            var read = await In(folder).GetAsync("src/engine", CancellationToken.None);

            Assert.Multiple(() => {
                Assert.That(File.Exists(Path.Combine(folder, "src.engine.stamp")), Is.True);
                Assert.That(read?.Id, Is.EqualTo("src/engine"));
                Assert.That(read?.Value, Is.EqualTo("one"));
            });
        } finally {
            TempFolder.Delete(folder);
        }
    }

    [Test]
    public async Task A_removed_entity_deletes_its_file() {
        var folder = TempFolder.Create();
        try {
            var files = In(folder);
            var stamp = new StampRecord("app", "one");
            files.Add(stamp);
            await files.SaveChangesAsync(CancellationToken.None);
            files.Remove(stamp);
            await files.SaveChangesAsync(CancellationToken.None);

            Assert.That(await files.ListAsync(_ => true, CancellationToken.None), Is.Empty);
        } finally {
            TempFolder.Delete(folder);
        }
    }

    [Test]
    public async Task A_file_with_no_id_is_not_an_entity() {
        var folder = TempFolder.Create();
        try {
            await File.WriteAllTextAsync(Path.Combine(folder, "old.stamp"), "{\"path\":\"old\",\"value\":\"one\"}");

            await Assert.MultipleAsync(async () => {
                Assert.That(await In(folder).GetAsync("old", CancellationToken.None), Is.Null);
                Assert.That(await In(folder).ListAsync(_ => true, CancellationToken.None), Is.Empty);
            });
        } finally {
            TempFolder.Delete(folder);
        }
    }

    static JsonFileRepository<StampRecord, string> In(string folder) =>
        new JsonFiles([]).In<StampRecord, string>(folder, Pattern, id => id.Replace('/', '.'));
}
