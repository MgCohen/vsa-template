namespace Umpire.CheckModel;

using System.Collections.Concurrent;
using Umpire.Config;

static class FactsCache {
    static readonly ConcurrentDictionary<string, Entry> Entries = new(StringComparer.OrdinalIgnoreCase);

    public static ProjectFacts Read(string file) {
        var info = new FileInfo(file);
        var modified = info.LastWriteTimeUtc.Ticks;
        var length = info.Length;
        if (Entries.TryGetValue(file, out var entry) && entry.Modified == modified && entry.Length == length) {
            return entry.ProjectFacts;
        }
        var name = StateLayout.PartsOf(file);
        var facts = FactsText.Read(StateFile.Read(file), name.Project, name.Target) with { Written = modified };
        Entries[file] = new Entry(modified, length, facts);
        return facts;
    }

    sealed record Entry(long Modified, long Length, ProjectFacts ProjectFacts);
}
