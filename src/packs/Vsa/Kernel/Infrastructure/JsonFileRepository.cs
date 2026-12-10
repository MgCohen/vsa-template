namespace Umpire.Vsa.Infrastructure;

using Umpire.Vsa.Domain;

public sealed class JsonFileRepository<T, TId>(
    string folder, string extension, Func<TId, string> nameOf, Func<T, string> write, Func<string, T?> read,
    bool checksFileName = false)
    : IRepository<T, TId>
    where T : Entity<TId>
    where TId : notnull {
    const string Any = "*";

    readonly Dictionary<TId, T?> changes = [];

    public string Folder { get; } = folder;

    public bool Touches { get; set; }

    public IReadOnlyList<string> Files => Directory.Exists(Folder) ? Directory.GetFiles(Folder, Any + extension) : [];

    public Task<T?> GetAsync(TId id, CancellationToken ct) => Task.FromResult(Read(FileOf(id)));

    public Task<List<T>> ListAsync(Func<T, bool> where, CancellationToken ct) =>
        Task.FromResult<List<T>>([.. Files.Select(Read).OfType<T>().Where(where)]);

    public void Add(T entity) => changes[entity.Id] = entity;

    public void Remove(T entity) => changes[entity.Id] = null;

    public Task SaveChangesAsync(CancellationToken ct) {
        foreach (var pair in changes) {
            if (pair.Value is { } entity) {
                SafeFile.Write(FileOf(pair.Key), write(entity), Touches);
            } else {
                SafeFile.Delete(FileOf(pair.Key));
            }
        }
        changes.Clear();
        return Task.CompletedTask;
    }

    public string FileOf(TId id) => Path.Combine(Folder, nameOf(id) + extension);

    public T? Read(string file) {
        if (SafeFile.Read(file) is not { } text) {
            return null;
        }
        T? entity;
        try {
            entity = read(text);
        } catch (FormatException e) {
            throw Unreadable(file, e.Message, e);
        }
        if (entity is not null && checksFileName) {
            if (entity.Id is null) {
                throw Unreadable(file, "the entity has no id.", null);
            }
            var expected = Path.GetFileName(FileOf(entity.Id));
            if (!string.Equals(expected, Path.GetFileName(file), StringComparison.Ordinal)) {
                throw Unreadable(file, $"the file holds the entity of the file {expected}.", null);
            }
        }
        return entity;
    }

    static InvalidDataException Unreadable(string file, string reason, Exception? inner) =>
        new($"The file {file} cannot be read into {typeof(T).Name}: {reason}", inner);
}
