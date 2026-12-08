namespace Blocks.Slices.FindBlocks;

using Blocks.Domain.Shared;
using Blocks.Infrastructure;
using Facts.Domain.Shared;
using Facts.Infrastructure;
using Model.Slices.ReadSources;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Config;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

sealed class FindBlocksHandler(IBus bus, RunOptions options, IFactSource<BinQuery, BinFacts> bins)
    : CommandHandler<FindBlocksCommand, FindBlocksResult> {
    public override async Task<Result<FindBlocksResult>> HandleAsync(IEnvelope<FindBlocksCommand> envelope) {
        var project = Path.GetFullPath(envelope.Message.Project);
        var sources = await bus.Publish(new ReadSourcesCommand(project), envelope.Cancellation);
        return Find(envelope.Message, project, sources.IsSuccess ? sources.Value.Projects : new Dictionary<string, ProjectSources>());
    }

    Result<FindBlocksResult> Find(FindBlocksCommand command, string project, IReadOnlyDictionary<string, ProjectSources> projects) {
        if (TargetRuntime.NewerThanEngine(Path.GetFullPath(command.Bin), options.Definitions) is { } newer) {
            return new Error(FindBlocksCommand.NewerRuntime, NewerRuntime(newer));
        }
        var read = new ReadOptions(options.References, options.IgnoredFolders) {
            Projects = LibrarySources.With(projects, Path.GetFullPath(command.Bin), command.LibraryRoot),
            Definitions = options.Definitions,
        };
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
        if (!found.IsSuccess) {
            return found;
        }
        var tree = found.Value.Blocks;
        var built = new HashSet<string>(bin.Dlls.Select(dll => dll.Name), StringComparer.OrdinalIgnoreCase);
        var names = ExpectedProjects.Of(tree.Current.Folder, tree.InnerFolders, options.IgnoredFolders, projects)
            .Where(name => projects.ContainsKey(name) || built.Contains(name)).ToList();
        var expected = found.Value with {
            Projects = names,
            NoFacts = [.. names.Where(name => !projects.ContainsKey(name))],
        };
        if (command.IsUsed) {
            return expected;
        }
        var used = UsedBlocks.Of(tree.Current.Folder, tree.Inner, entries, bin);
        return WithProjects(expected with { Blocks = tree with { Used = used } });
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
        // A block with facts files in State/ takes its projects from the facts files: the .csproj files can be IDE files (Unity).
        var facts = StateFacts.Of(folder);
        IReadOnlyList<Finding> checks = facts.HasAny
            ? []
            : ProjectCheck.Findings(folder, BlockProjects.In(folder, found.Blocks.InnerFolders), BlockProjects.HasConfigFile(folder));
        Finding[] definition = IsApp(found.Blocks.Current)
            && DefinitionFolder.Of(folder, options.IgnoredFolders) is { HasSource: true, HasProject: false }
            && !facts.CoversDefinition(folder)
            ? [ProjectCheck.NoDefinitionProject(folder)]
            : [];
        return found with { Findings = [.. found.Findings, .. checks, .. definition] };
    }
}
