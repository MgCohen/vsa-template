namespace Engine.Tests;

using Facts.Infrastructure.Json;
using global::Tests.Shared;
using Umpire.Vsa.Domain;
using Umpire.Vsa.Infrastructure;

[Parallelizable(ParallelScope.Self)]
public sealed class JsonFileRepositoryTests {
    const string Pattern = ".sample";

    [Test]
    public async Task A_saved_entity_reads_back_with_its_id_and_value() {
        var folder = TempFolder.Create();
        try {
            var files = In(folder);
            files.Add(new Sample("src/engine", "one"));
            await files.SaveChangesAsync(CancellationToken.None);

            var read = await In(folder).GetAsync("src/engine", CancellationToken.None);

            Assert.Multiple(() => {
                Assert.That(File.Exists(Path.Combine(folder, "src.engine.sample")), Is.True);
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
            var sample = new Sample("app", "one");
            files.Add(sample);
            await files.SaveChangesAsync(CancellationToken.None);
            files.Remove(sample);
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
            await File.WriteAllTextAsync(Path.Combine(folder, "old.sample"), "{\"path\":\"old\",\"value\":\"one\"}");

            await Assert.MultipleAsync(async () => {
                Assert.That(await In(folder).GetAsync("old", CancellationToken.None), Is.Null);
                Assert.That(await In(folder).ListAsync(_ => true, CancellationToken.None), Is.Empty);
            });
        } finally {
            TempFolder.Delete(folder);
        }
    }

    static JsonFileRepository<Sample, string> In(string folder) =>
        new JsonFiles([]).In<Sample, string>(folder, Pattern, id => id.Replace('/', '.'));

    sealed class Sample : Entity<string> {
        public Sample(string id, string value) {
            Id = id;
            Value = value;
        }

        public string Value { get; }
    }
}
