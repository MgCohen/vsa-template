namespace Blocks.Slices.FindBlocks;

using Blocks.Domain.Shared;
using Blocks.Infrastructure;
using Facts.Domain.Shared;
using Facts.Infrastructure;
using Operations.Domain.Shared;
using Umpire.Messages.Contracts;

static class BlockSearch {
    public const string Example = "Umpire.Vsa.Definition.VsaDefinition, Umpire.Vsa.Definition";

    const int ShownTypes = 5;

    public static bool IsDeclared(string declared) => !string.IsNullOrWhiteSpace(declared);

    public static string? Folder(string project, string declared, IReadOnlyList<BlockEntry> entries) =>
        IsDeclared(declared) ? Full(declared) : Nearest(Full(project), entries);

    public static Result<FindBlocksResult> Find(string project, string? folder, IReadOnlyList<BlockEntry> entries, BinIndex bin) {
        if (folder is null) {
            return new Error(
                FindBlocksCommand.NoBlock, string.Join(" ", Unloaded(project, bin).Prepend(NoBlock(project))));
        }
        var all = entries.Where(e => IsAtOrUnder(e.Folder, folder)).Distinct().ToList();
        var found = all.GroupBy(e => e.Folder, StringComparer.OrdinalIgnoreCase)
            .SelectMany(block => CheckEntries([.. block], bin)).ToList();
        var shadowed = found.Where(e => e.Form == EntryForm.File && found.Any(code => IsCodeIn(code, e.Folder)))
            .ToList();
        var scoped = found.Except(shadowed).ToList();
        var own = scoped.Where(e => Same(e.Folder, folder)).ToList();
        if (Problems(own) is { Count: > 0 } problems && problems[0] is var stop) {
            return new Error(stop.Code, stop.Message);
        }
        var inner = scoped.Except(own).ToList();
        var app = new BlockEntry(folder, EntryForm.App, null, folder);
        var current = own.FirstOrDefault() ?? app;
        if (current.Form == EntryForm.Definition && HasAppClass(folder, inner, bin)) {
            current = app;
        }
        Finding[] findings = [.. shadowed.Select(CodeWins), .. Problems(inner)];
        return new FindBlocksResult(findings, new BlockTree(current with { Folder = folder }, inner), bin);
    }

    public static string NoBlock(string project) =>
        $"No check entry is in {Full(project)} or in a folder above it. "
        + "Add an app class, a definition in a Definition folder, a Block<TDefinition> type, the AssemblyMetadata \"Umpire.Architecture\" "
        + $"or the key {EntryFiles.Key} in a {EntryFiles.Name} file, "
        + "or give the block folder with --block (MSBuild property UmpireBlock).";

    static IEnumerable<string> Unloaded(string project, BinIndex bin) => bin.Dlls.SelectMany(dll => dll.Unloaded)
        .Where(type => IsAtOrUnder(type.Source, Full(project)))
        .OrderBy(type => type.Source.Length)
        .Take(ShownTypes)
        .Select(type => type.ToString());

    static IEnumerable<BlockEntry> CheckEntries(IReadOnlyList<BlockEntry> block, BinIndex bin) {
        var apps = block.Where(e => e.Form == EntryForm.App).ToList();
        var definitions = Leaves([.. block.Where(e => e.Form == EntryForm.Definition)], bin);
        var named = block.Except(apps).Where(e => e.Form != EntryForm.Definition).ToList();
        if (apps.Count > 0) {
            var files = named.Where(e => e.Form == EntryForm.File);
            return named.Count == 0 ? apps
                : bin.Definitions.Any(d => Same(d.Folder ?? "", block[0].Folder)) || definitions.Count > 0 ? apps.Concat(files)
                : named.Select(e => e with { HasApp = true });
        }
        return definitions.Where(d => named.All(e => e.Definition != d.Definition)).Concat(named);
    }

    static bool HasAppClass(string folder, IReadOnlyList<BlockEntry> inner, BinIndex bin) {
        var projects = inner.Where(e => e.Form != EntryForm.App || e.HasProject).ToList();
        return bin.Dlls.SelectMany(dll => dll.AppClasses).Any(app => IsAtOrUnder(app.Source, folder)
            && !projects.Any(e => IsAtOrUnder(app.Source, e.Folder)));
    }

    static IReadOnlyList<BlockEntry> Leaves(IReadOnlyList<BlockEntry> entries, BinIndex bin) {
        var types = bin.Definitions.Where(d => entries.Any(e => e.Definition == d.Type)).ToList();
        var bases = types.Except(DefinitionType.Leaves(types)).Select(d => d.Type).ToList();
        return [.. entries.Where(e => !bases.Contains(e.Definition!))];
    }

    static IReadOnlyList<Finding> Problems(IReadOnlyList<BlockEntry> entries) => [
        .. entries.GroupBy(e => e.Folder, StringComparer.OrdinalIgnoreCase).Select(TwoEntries).OfType<Finding>(),
        .. entries.Where(e => e.Problem is not null).Select(BadDefinition)];

    static Finding? TwoEntries(IGrouping<string, BlockEntry> block) {
        var entries = block.GroupBy(e => e.Key).Select(g => g.First()).ToList();
        return entries.Count > 1
            ? Error(FindBlocksCommand.TwoEntries, entries[0].Source,
                $"The block {block.Key} has more than one check entry: {string.Join(", ", entries)}. "
                + "A block has exactly one check entry. Keep one, or move one to its own folder.")
            : null;
    }

    static Finding CodeWins(BlockEntry file) =>
        new(FindBlocksCommand.CodeWins, FindingSeverity.Warning,
            $"The block {file.Folder} has a check entry in code and the key {EntryFiles.Key} in {file.Source}. "
            + $"The entry in code wins. Remove the key {EntryFiles.Key}.", file.Source);

    static bool IsCodeIn(BlockEntry entry, string folder) => entry.Form != EntryForm.File && Same(entry.Folder, folder);

    static Finding BadDefinition(BlockEntry entry) =>
        Error(FindBlocksCommand.BadDefinition, entry.Source,
            $"{Capital(entry.ToString())} {entry.Problem}. "
            + $"Name the definition with its full type name and its assembly, for example \"{Example}\".");

    static Finding Error(string code, string file, string message) => new(code, FindingSeverity.Error, message, file);

    static string? Nearest(string project, IReadOnlyList<BlockEntry> entries) => entries
        .Select(e => e.Folder)
        .Where(folder => IsAtOrUnder(project, folder))
        .OrderByDescending(folder => folder.Length)
        .FirstOrDefault();

    static bool IsAtOrUnder(string path, string folder) =>
        Same(path, folder) || path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    static string Full(string path) => DiskPath.Of(path);

    static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
}
