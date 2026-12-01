namespace Blocks.Slices.FindBlocks;

using Blocks.Domain.Shared;
using Blocks.Infrastructure;
using Facts.Domain.Shared;
using Facts.Infrastructure;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Config;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class FindBlocksHandler(RunOptions options, IFactSource<BinQuery, BinFacts> bins)
    : CommandHandler<FindBlocksCommand, FindBlocksResult> {
    public override Task<Result<FindBlocksResult>> HandleAsync(IEnvelope<FindBlocksCommand> envelope) =>
        Task.FromResult(Find(envelope.Message));

    Result<FindBlocksResult> Find(FindBlocksCommand command) {
        var project = Path.GetFullPath(command.Project);
        if (TargetRuntime.NewerThanEngine(Path.GetFullPath(command.Bin)) is { } newer) {
            return new Error(BlocksCodes.NewerRuntime, NewerRuntime(newer));
        }
        var read = new ReadOptions(options.References, options.SourceRoot, options.IgnoredFolders);
        using var facts = bins.Read(new BinQuery(Path.GetFullPath(command.Bin), read));
        var bin = facts.Index;
        var above = EntryFiles.Above(BlockSearch.IsDeclared(command.Declared) ? Path.GetFullPath(command.Declared) : project);
        var folder = BlockSearch.Folder(project, command.Declared, [.. bin.Entries, .. above]);
        if (folder is not null) {
            var aliases = FolderAliasConfig.Of(UmpireConfig.Find(folder), folder);
            bin = bin.WithDefinitionFolders(definition => aliases.DefinitionBlock(folder, definition),
                source => aliases.BlockOfAliasedSource(folder, source));
        }
        IReadOnlyList<BlockEntry> files = folder is null ? above : [.. above, .. EntryFiles.Below(folder)];
        IReadOnlyList<BlockEntry> entries = [.. bin.Entries, .. files.Select(facts.Check)];
        var found = BlockSearch.Find(project, folder, entries, bin);
        if (!found.IsSuccess || command.IsUsed) {
            return found;
        }
        var tree = found.Value.Blocks;
        var used = UsedBlocks.Of(tree.Current.Folder, tree.Inner, entries, bin);
        return WithProjects(found.Value with { Blocks = tree with { Used = used } });
    }

    public static string NewerRuntime(NewerDll newer) =>
        $"{Path.GetFileName(newer.Dll)} targets .NET {newer.Runtime.Major}, and the engine runs on .NET {Environment.Version}, "
        + $"so the engine cannot load the app. Install .NET {newer.Runtime.Major}, "
        + "or run the engine with 'dotnet exec --roll-forward LatestMajor'.";

    static bool IsApp(BlockEntry entry) => entry.Form == EntryForm.App || entry.HasApp;

    FindBlocksResult WithProjects(FindBlocksResult found) {
        if (!options.ProjectChecks) {
            return found;
        }
        var folder = found.Blocks.Current.Folder;
        // A block with snapshots in State/ takes its projects from the snapshots: the .csproj files can be IDE files (Unity).
        var snapshots = StateSnapshots.Of(folder);
        IReadOnlyList<Finding> checks = snapshots.HasAny
            ? []
            : ProjectCheck.Findings(folder, BlockProjects.In(folder, found.Blocks.InnerFolders), BlockProjects.HasConfigFile(folder));
        Finding[] definition = IsApp(found.Blocks.Current)
            && DefinitionFolder.Of(folder, options.IgnoredFolders) is { HasSource: true, HasProject: false }
            && !snapshots.CoversDefinition(folder)
            ? [ProjectCheck.NoDefinitionProject(folder)]
            : [];
        return found with { Findings = [.. found.Findings, .. checks, .. definition] };
    }
}
