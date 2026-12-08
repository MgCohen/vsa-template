using Blocks.Domain.Shared;
using Facts.Domain.Shared;
using Facts.Infrastructure;
using LoadApp.Domain.Shared;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Architecture;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;

namespace LoadApp.Slices.LoadApp;

sealed class LoadAppHandler(RunOptions options, IFactSource<DefinitionQuery, IDefinitionLoader> definitions)
    : CommandHandler<LoadAppCommand, AppInput> {
    public override Task<Result<AppInput>> HandleAsync(IEnvelope<LoadAppCommand> envelope) =>
        Task.FromResult(Load(envelope.Message));

    static bool IsInInnerBlock(BinDll dll, BlockTree blocks, Umpire.IO.IgnoredFolders ignored) =>
        blocks.InnerFolders.Any(inner => dll.HasSourceUnder(inner, ignored));

    Result<AppInput> Load(LoadAppCommand command) {
        var blocks = command.Blocks;
        var root = blocks.Current.Folder;
        var bin = command.Bin;
        var loader = definitions.Read(new DefinitionQuery(bin.Bin, options.References, options.Definitions));
        var skip = Names(command.Skip);
        var app = bin.AppDlls(root, skip);
        if (app.Count == 0) {
            return new Error(LoadAppCommand.NoAppAssembly, $"No assembly in {bin.Bin} has source files under the block folder {root} in its facts file in State/Facts/. "
                + "Build the projects of the block with the Umpire analyzer, so that each compile writes its facts file, "
                + "and give the output folder of the host project to --bin.");
        }
        var ignored = Umpire.Config.RootConfig.IgnoredIn(root, options.IgnoredFolders);
        bool IsSkipped(string? source) {
            return source is not null && DefinitionFolder.IsSkippedSource(root, source, ignored);
        }
        var searched = app.Select(dll => dll with { Unloaded = [.. dll.Unloaded.Where(u => !IsSkipped(u.Source))] }).ToList();
        var found = Definition(blocks, searched, [.. bin.Definitions.Where(d => !IsSkipped(d.Source))], loader,
            DefinitionFolder.Of(root, options.IgnoredFolders).HasSource);
        if (found.Error is { } error) {
            return error;
        }
        var definition = found.Value;
        return new AppInput(definition, blocks) {
            Findings = command.IsUsed
                ? []
                : [.. options.ProjectChecks ? Unloaded(root, bin) : [], .. LeftOut(root, skip)],
            // A definition assembly is not a required project: the check reads the definition facts file of the block apart
            // (StateModel.DefinitionOf), and StateModel.OwnOf adds a definition project below the block if it wrote facts.
            Projects = [.. app
                .Where(dll => dll.Definitions.Count == 0 && !IsInInnerBlock(dll, blocks, bin.IgnoredFolders))
                .Select(dll => dll.Name)],
        };
    }

    IEnumerable<Finding> LeftOut(string root, string[] skip) {
        var parts = new[] {
            options.IgnoredFolders.Count > 0
                ? $"the ignored folders {string.Join(", ", options.IgnoredFolders)}"
                : null,
            skip.Length > 0 ? $"the skipped DLLs {string.Join(", ", skip)}" : null,
        }.OfType<string>().ToList();
        return parts.Count == 0 ? [] : [new Finding(LoadAppCommand.LeftOut, FindingSeverity.Info,
            $"The check of the block {root} leaves out {string.Join(" and ", parts)}.")];
    }

    List<Finding> Unloaded(string root, BinIndex bin) => [.. DefinitionFolder.Below(root, options.IgnoredFolders)
        .Where(folder => !bin.Dlls.Any(dll => dll.HasSourceUnder(folder, Umpire.IO.IgnoredFolders.Default)))
        .Select(folder => new Finding(LoadAppCommand.UnloadedDefinition, FindingSeverity.Warning,
            $"The folder {folder} has definition source files, and no DLL of the bin has them, so no check uses them. "
            + $"If the folder has no project, add one, for example <Name>.{DefinitionType.FolderName}.csproj. If the folder is below "
            + "a nested project, reference the nested project from the root project. If the files are not a definition of this app, add the folder to "
            + "umpire.check.ignored_folders.", folder))];

    internal static Result<Definition> Definition(
        BlockTree blocks, IReadOnlyList<BinDll> app, IReadOnlyList<DefinitionType> definitions, IDefinitionLoader loader,
        bool hasDefinitionSource = false) {
        var entry = blocks.Current;
        var found = DefinitionSearch.Find(entry, app, definitions, blocks.Inner, hasDefinitionSource);
        if (found.Error is { } error) {
            return error;
        }
        var packed = found.Value == entry.Type ? entry.Packed : null;
        return packed is not null && !loader.TakesPacked(found.Value)
            ? new Error(LoadAppCommand.NoPackedConstructor,
                $"The block definition {found.Value.FullName} has no public constructor with one Definition parameter, "
                + $"so the engine cannot check the kernel of the pack with {packed.FullName}. "
                + "Use the same Umpire version for the pack and the engine (see UMP030401).")
            : loader.CreateDefinition(found.Value, packed);
    }

    static string[] Names(string list) => [.. list.Split(',').Select(name => name.Trim()).Where(name => name.Length > 0)];
}
