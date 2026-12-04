namespace Umpire.CheckModel;

using System.Collections.Concurrent;

static class SnapshotCache {
    static readonly ConcurrentDictionary<string, Entry> Entries = new(StringComparer.OrdinalIgnoreCase);

    public static Snapshot Read(string file) {
        var info = new FileInfo(file);
        var modified = info.LastWriteTimeUtc.Ticks;
        var length = info.Length;
        if (Entries.TryGetValue(file, out var entry) && entry.Modified == modified && entry.Length == length) {
            return entry.Snapshot;
        }
        var snapshot = SnapshotText.Read(StateFile.Read(file)) with { Written = modified };
        Entries[file] = new Entry(modified, length, snapshot);
        return snapshot;
    }

    sealed record Entry(long Modified, long Length, Snapshot Snapshot);
}
