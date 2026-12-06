namespace Facts.Infrastructure.Json;

using System.Text.Json;
using Umpire.Config;
using Umpire.Vsa.Domain;
using Umpire.Vsa.Infrastructure;

public sealed class JsonFileRepository<T, TId>(
    string folder, string pattern, Func<TId, string> valueOf, JsonFiles files) : IRepository<T, TId>
    where T : Entity<TId>
    where TId : notnull {
    const string LockExtension = ".lock";
    const string TemporaryExtension = ".tmp";
    const int Tries = 100;
    const int WaitMilliseconds = 20;

    readonly Dictionary<TId, T?> changes = [];

    public string Folder { get; } = folder;

    public bool KeepsTime { get; set; }

    public Task<T?> GetAsync(TId id, CancellationToken ct) => Task.FromResult(Read(FileOf(id)));

    public Task<List<T>> ListAsync(Func<T, bool> where, CancellationToken ct) =>
        Task.FromResult<List<T>>(Directory.Exists(Folder)
            ? [.. Directory.GetFiles(Folder, StatePaths.SearchOf(pattern)).Select(Read).OfType<T>().Where(where)]
            : []);

    public void Add(T entity) => changes[entity.Id] = entity;

    public void Remove(T entity) => changes[entity.Id] = null;

    public Task SaveChangesAsync(CancellationToken ct) {
        foreach (var pair in changes) {
            if (pair.Value is { } entity) {
                Save(FileOf(pair.Key), files.Write(entity), KeepsTime);
            } else {
                Retry(() => Delete(FileOf(pair.Key)));
            }
        }
        changes.Clear();
        return Task.CompletedTask;
    }

    public string FileOf(TId id) => Path.Combine(Folder, StatePaths.FileOf(pattern, valueOf(id)));

    public string? TextOf(string file) => Text(file);

    static bool Delete(string file) {
        File.Delete(file);
        return true;
    }

    static bool Touch(string file) {
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow);
        return true;
    }

    static string? Text(string file) => File.Exists(file) ? Retry(() => File.ReadAllText(file)) : null;

    static void Save(string file, string text, bool keepsTime) {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using (Lock(file + LockExtension)) {
            if (Text(file) == text) {
                if (!keepsTime) {
                    Retry(() => Touch(file));
                }
                return;
            }
            var temporary = $"{file}.{Guid.NewGuid():N}{TemporaryExtension}";
            try {
                File.WriteAllText(temporary, text);
                Retry(() => Move(temporary, file));
            } finally {
                File.Delete(temporary);
            }
        }
    }

    static FileStream Lock(string file) => Retry(() =>
        new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose));

    static bool Move(string from, string to) {
        if (File.Exists(to)) {
            File.Replace(from, to, null);
        } else {
            File.Move(from, to);
        }
        return true;
    }

    static TResult Retry<TResult>(Func<TResult> action) {
        for (var attempt = 1; ; attempt++) {
            try {
                return action();
            } catch (Exception e) when (attempt < Tries && CanPass(e)) {
                Thread.Sleep(WaitMilliseconds);
            }
        }
    }

    static bool CanPass(Exception e) =>
        e is UnauthorizedAccessException or IOException and not (FileNotFoundException or DirectoryNotFoundException);

    T? Read(string file) => Text(file) is { } text ? EntityOf(text) : null;

    T? EntityOf(string text) {
        try {
            return files.Read<T>(text);
        } catch (JsonException) {
            return null;
        }
    }
}
