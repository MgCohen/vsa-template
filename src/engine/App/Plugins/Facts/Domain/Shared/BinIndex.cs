namespace Facts.Domain.Shared;

using Umpire.Architecture;
using Umpire.IO;

public sealed record BinIndex(string Bin, IReadOnlyList<BinDll> Dlls, IReadOnlyList<BlockEntry> Entries) {
    public IReadOnlyList<DefinitionType> Definitions => [.. Dlls.SelectMany(d => d.Definitions)];

    internal IgnoredFolders IgnoredFolders { get; init; } = Umpire.IO.IgnoredFolders.Default;

    public BinIndex WithDefinitionFolders(
        Func<string, string> folderOf, Func<string, string?> blockOfAliasedSource) => this with {
        Dlls = [.. Dlls.Select(dll => dll with {
            Definitions = [.. dll.Definitions.Select(d => d.In(folderOf))],
            Unloaded = [.. dll.Unloaded.Select(u => u.In(folderOf, blockOfAliasedSource))],
        })],
        Entries = [.. Entries.Select(e => e.Form == EntryForm.Definition ? e with { Folder = folderOf(e.Folder) } : e)],
    };

    public IReadOnlyList<BinDll> AppDlls(string blockFolder, IReadOnlyList<string> skip) =>
        [.. Dlls.Where(d => !Skipped(d.Name, skip) && d.HasSourceUnder(blockFolder, IgnoredFolders))];

    public IReadOnlyList<BinDll> ExternalDlls(IReadOnlyList<string> names) =>
        [.. Dlls.Where(d => names.Any(e => d.Name == e || d.Name.StartsWith(e + ".", StringComparison.Ordinal)))];

    public IReadOnlyList<BinDll> ReferencedDlls(IReadOnlyList<BinDll> app, IReadOnlyList<string> skip) {
        var byName = Dlls.ToDictionary(d => d.Name, StringComparer.OrdinalIgnoreCase);
        var found = new Dictionary<string, BinDll>(StringComparer.OrdinalIgnoreCase);
        var next = new Queue<BinDll>(app);
        while (next.TryDequeue(out var dll)) {
            foreach (var reference in dll.References) {
                if (BinDll.IsSystem(reference) || found.ContainsKey(reference) || Skipped(reference, skip)
                    || app.Any(a => a.Name == reference) || !byName.TryGetValue(reference, out var referenced)) {
                    continue;
                }
                found[reference] = referenced;
                next.Enqueue(referenced);
            }
        }
        return [.. found.Values];
    }

    static bool Skipped(string name, IReadOnlyList<string> skip) => skip.Contains(name, StringComparer.OrdinalIgnoreCase);
}
