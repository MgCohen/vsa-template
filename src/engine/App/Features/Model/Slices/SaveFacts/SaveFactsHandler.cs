namespace Model.Slices.SaveFacts;

using Facts.Domain.Shared.Compile;
using Facts.Infrastructure;
using Model.Infrastructure;
using Operations.Domain.Shared;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Commands;
using Finding = Operations.Domain.Shared.Finding;

sealed class SaveFactsHandler(CompileChecks checks, IFactSource<ModelQuery, IModelFacts> source)
    : CommandHandler<SaveFactsCommand, SaveFactsResult> {
    public override Task<Result<SaveFactsResult>> HandleAsync(IEnvelope<SaveFactsCommand> envelope) =>
        Task.FromResult<Result<SaveFactsResult>>(
            new SaveFactsResult(Save(envelope.Message.Project, envelope.Message.HasErrors)));

    static IReadOnlyList<Finding> NotSaved(CompileProject project, string reason) =>
        [new Finding(
            DataCodes.NotSaved, FindingSeverity.Warning, $"The facts of {project.Name} are not saved: {reason}") {
            Kind = FindingKind.Data,
        }];

    static void SaveLibrary(CompileProject project, IModelFacts facts, ProjectFacts full) {
        if (project.Model.Library is { Length: > 0 } library) {
            var export = LibraryExport.Of(full.Project, full.Root ?? "", facts.Files, null, path => LibraryPath(path, project.Model.LibraryRoot));
            FactsFile.SaveLibrary(library, export);
        }
    }

    static IReadOnlyList<Finding> SaveTo(CompileProject project, FactsTarget place, ProjectFacts full) {
        var relative = place.RootFolder.Length == 0 ? full : FactsFile.RelativeTo(full, place.RootFolder);
        var saved = relative with { ProjectFile = place.ProjectFile };
        if (place.OtherProject(saved) is { } other) {
            return [new Finding(DataCodes.SameAssembly, FindingSeverity.Error,
                $"The facts of {project.Name} are not saved: the project in {other} has the same assembly name, "
                + $"and its facts file is in {place.File}. Give {place.ProjectFile ?? project.Name} "
                + "another assembly name, or remove the facts file of the old project.") { Kind = FindingKind.Data }];
        }
        FactsFile.Save(place.File, place.Id, saved);
        return [];
    }

    static string LibraryPath(string path, string? root) => root is { Length: > 0 } && BlockPath.IsUnder(root, path)
        ? LibraryExport.MappedRoot + BlockPath.Of(root, path)
        : path.Replace('\\', '/');

    static string? FolderOf(CompileProject project) =>
        project.Model.ProjectFolder is { Length: > 0 } given ? BlockPath.Full(given)
        : project.Model.SourceFolders.Count > 0 ? project.Model.SourceFolders[0]
        : null;

    static ProjectFacts Full(
        CompileProject project, IModelFacts facts, string block, IReadOnlyList<string> notCompiled) =>
        facts.Full() with {
            NotCompiled = notCompiled,
            Root = BlockPath.Full(block),
            Target = project.Model.Target,
        };

    IReadOnlyList<Finding> Save(CompileProject project, bool hasErrors) {
        var load = checks.Load(project);
        if (load.Loaded is not { } loaded) {
            var savesOnly = load.CanSave && project.Model.Saves && !hasErrors
                && ArchitectureLoader.SavesOnly(project.Model, load.Target);
            return savesOnly ? SaveUnloaded(project, load.Target) : [];
        }
        if (!project.Model.Saves || hasErrors) {
            return [];
        }
        if (loaded.NotCompiled is null) {
            return NotSaved(project, "a folder of the project cannot be read.");
        }
        try {
            var full = Full(project, loaded.Facts, loaded.Block, loaded.NotCompiled);
            SaveLibrary(project, loaded.Facts, full);
            return SaveTo(project, load.Target!, full);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return NotSaved(project, e.Message);
        }
    }

    IReadOnlyList<Finding> SaveUnloaded(CompileProject project, FactsTarget? target) {
        if (FolderOf(project) is not { } folder) {
            return NotSaved(project, "the project has no source folder.");
        }
        try {
            var facts = source.Read(new ModelQuery(project, folder));
            var ignored = FactsScope.IgnoredFolders(target?.BlockFolder ?? folder);
            if (ArchitectureLoader.NotCompiled(facts, folder, ignored) is not { } notCompiled) {
                return NotSaved(project, "a folder of the project cannot be read.");
            }
            var full = Full(project, facts, folder, notCompiled);
            SaveLibrary(project, facts, full);
            return target is null ? [] : SaveTo(project, target, full);
        } catch (Exception e) when (ArchitectureLoader.IsLoadError(e)) {
            return NotSaved(project, e.Message);
        }
    }
}
