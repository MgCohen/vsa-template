namespace UmpireEngine;

using System.Collections.Concurrent;
using System.Collections.Immutable;
using Facts.Domain.Shared.Compile;
using Jobs.Slices.CompileJob;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Umpire.Config;

sealed class CompileRun {
    const string FolderProperty = "build_property.ProjectDir";
    const string ModeProperty = "build_property.UmpireCheckMode";
    const string TargetProperty = "build_property.TargetFramework";
    const string TargetsProperty = "build_property.TargetFrameworks";
    const string ProjectFileProperty = "build_property.MSBuildProjectFullPath";
    const string LibraryProperty = "build_property.UmpireLibrary";
    const string LibraryRootProperty = "build_property.UmpireLibraryRoot";
    const string RequestType = "Umpire.Messages.Contracts.IRequest`1";
    const string LibrariesFolder = "libraries";
    const string CheckProperty = "build_property.UmpireCheck";

    readonly Compilation compilation;
    readonly CompileProject project;
    readonly INamedTypeSymbol? request;
    readonly ConcurrentQueue<Diagnostic> atEnd = new();
    readonly Dictionary<string, SyntaxTree> trees = new(StringComparer.Ordinal);
    readonly HashSet<SyntaxTree> generated = [];
    int failed;
    bool inModel;
    bool checksTypes;

    CompileRun(Compilation compilation, CompileProject project, AnalyzerOptions options, CancellationToken cancellation) {
        this.compilation = compilation;
        this.project = project;
        request = compilation.GetTypeByMetadataName(RequestType);
        foreach (var tree in compilation.SyntaxTrees.Where(tree => !trees.ContainsKey(tree.FilePath))) {
            trees.Add(tree.FilePath, tree);
        }
        generated.UnionWith(compilation.SyntaxTrees.Where(tree => GeneratedFiles.Is(tree, options, cancellation)));
    }

    public static CompileRun Start(Compilation compilation, AnalyzerOptions options, CancellationToken cancellation) {
        var global = options.AnalyzerConfigOptionsProvider.GlobalOptions;
        _ = TreePaths.BaseOf(compilation, options);
        var config = ConfigFileOf(options);
        var searched = ConfigSearchFolders(compilation, Value(global, FolderProperty));
        var found = config is null ? RootConfig.NearestFile(searched) : null;
        var project = new CompileProject(
            compilation.AssemblyName ?? "",
            config?.Path ?? found ?? "",
            config?.GetText(cancellation)?.ToString() ?? (found is null ? "" : TextOf(found)),
            [.. Descriptors.CodeRules.Where(id => RuleSuppression.IsOff(id, compilation, cancellation))],
            [.. compilation.ReferencedAssemblyNames.Select(assembly => assembly.Name)],
            new ModelSettings(
                Value(global, FolderProperty), Value(global, ModeProperty), SourceFolders(compilation), BuildHost.Saves(global)) {
                Target = Value(global, TargetProperty),
                TargetFrameworks = Value(global, TargetsProperty),
                ProjectFile = Value(global, ProjectFileProperty),
                Library = Value(global, LibraryProperty),
                LibraryRoot = Value(global, LibraryRootProperty),
                ReferenceFacts = [.. options.AdditionalFiles.Select(file => file.Path).Where(IsFactsFile)],
                ChecksTypes = !string.Equals(Value(global, CheckProperty), "false", StringComparison.OrdinalIgnoreCase),
            });
        CompileProjects.Add(project, compilation);
        var run = new CompileRun(compilation, project, options, cancellation);
        var report = CompileApp.Send(new CompileJobRequest(project, CompileStage.Start), cancellation);
        run.inModel = report.InModel;
        run.checksTypes = report.ChecksTypes;
        foreach (var diagnostic in run.Diagnostics(report)) {
            run.atEnd.Enqueue(diagnostic);
        }
        return run;
    }

    public void File(SemanticModelAnalysisContext context) {
        if (context.IsGeneratedCode) {
            return;
        }
        var file = CodeFileReader.Read(context.SemanticModel, context.CancellationToken);
        Report(new CompileJobRequest(project, CompileStage.File, File: file), context.ReportDiagnostic, context.CancellationToken);
    }

    public void Type(SymbolAnalysisContext context) {
        if (!checksTypes) {
            return;
        }
        var type = CodeTypeReader.Read(
            (INamedTypeSymbol)context.Symbol, context.IsGeneratedCode ? null : request, compilation, generated.Contains);
        Report(new CompileJobRequest(project, CompileStage.Type, Type: type), context.ReportDiagnostic, context.CancellationToken);
    }

    public void End(CompilationAnalysisContext context) {
        var model = project.Model;
        var hasErrors = model.Saves && HasErrors(context.Compilation, inModel, project.ConfigPath.Length > 0 || model.Library is not null,
            context.CancellationToken);
        Report(new CompileJobRequest(project, CompileStage.End, HasErrors: hasErrors), context.ReportDiagnostic, context.CancellationToken);
        while (atEnd.TryDequeue(out var diagnostic)) {
            context.ReportDiagnostic(diagnostic);
        }
    }

    internal static List<string> ConfigSearchFolders(Compilation compilation, string? projectFolder) {
        var own = SourceFolders(compilation).Where(IsOwnFolder).ToList();
        return own.Count == 0 && projectFolder is not null && IsOwnFolder(projectFolder) ? [projectFolder] : own;
    }

    static bool HasErrors(Compilation compiled, bool inModel, bool savesOwn, CancellationToken cancellation) {
        if (inModel) {
            return compiled.GetDiagnostics(cancellation).Any(IsError);
        }
        return savesOwn
            && (compiled.GetParseDiagnostics(cancellation).Any(IsError) || compiled.GetDeclarationDiagnostics(cancellation).Any(IsError));
    }

    static bool IsError(Diagnostic diagnostic) => diagnostic.DefaultSeverity == DiagnosticSeverity.Error;

    static bool IsFactsFile(string path) => path.EndsWith(StateLayout.FactsExtension, StringComparison.OrdinalIgnoreCase)
        || (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            && string.Equals(Path.GetFileName(Path.GetDirectoryName(path)), LibrariesFolder, StringComparison.OrdinalIgnoreCase));

    static AdditionalText? ConfigFileOf(AnalyzerOptions options) =>
        options.AdditionalFiles.FirstOrDefault(file =>
            string.Equals(Path.GetFileName(file.Path), CompileProject.ConfigFile, StringComparison.OrdinalIgnoreCase));

    // A folder of the compilation that is not build output and not a shared build folder (a name that ends with ~).
    static bool IsOwnFolder(string folder) => !folder.Split('/', '\\').Any(part =>
        part.EndsWith("~", StringComparison.Ordinal) || Umpire.IO.IgnoredFolders.IsBuildOutput(part));

    static string TextOf(string file) {
        try {
            return RootConfig.ReadText(file);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return "";
        }
    }

    static string? Value(AnalyzerConfigOptions options, string key) =>
        options.TryGetValue(key, out var value) && value.Length > 0 ? value : null;

    static IReadOnlyList<string> SourceFolders(Compilation compilation) => [.. compilation.SyntaxTrees
        .Select(tree => TreePaths.OnDisk(tree.FilePath, TreePaths.BaseOf(compilation))).OfType<string>()
        .Select(Path.GetDirectoryName)
        .OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)];

    void Report(CompileJobRequest job, Action<Diagnostic> report, CancellationToken cancellation) {
        CompileJobReport result;
        try {
            result = CompileApp.Send(job, cancellation);
        } catch (Exception e) when (CompileApp.IsFailure(e)) {
            if (Interlocked.Exchange(ref failed, 1) == 0) {
                atEnd.Enqueue(CompileApp.IsLoadFailure(e)
                    ? Descriptors.LoadFailure(CompileApp.Reason(e))
                    : Descriptors.Failure($"The compile job of {project.Name} failed: {CompileApp.Reason(e)}"));
            }
            return;
        }
        foreach (var diagnostic in Diagnostics(result)) {
            report(diagnostic);
        }
    }

    IEnumerable<Diagnostic> Diagnostics(CompileJobReport report) {
        foreach (var finding in report.Findings) {
            var location = LocationOf(finding);
            if (Descriptors.Of(finding.Code) is not { } descriptor) {
                yield return Descriptors.Failure($"{finding.Code}: {finding.Message}", location);
                continue;
            }
            var properties = FindingProperties.Of(finding).ToImmutableDictionary(pair => pair.Key, pair => (string?)pair.Value);
            yield return finding.Severity == FindingSeverity.Warning || finding.Code == RunCodes.CouldNotRun
                ? Diagnostic.Create(descriptor, location, properties, finding.Message)
                : Diagnostic.Create(descriptor, location, SeverityOf(finding.Severity), additionalLocations: null, properties, finding.Message);
        }
    }

    Location LocationOf(Finding finding) {
        if (finding.File is not { } file) {
            return Location.None;
        }
        if (finding.Length is not { } length || !trees.TryGetValue(file, out var tree)) {
            return CompileFacts.LocationOf(compilation, file, finding.Line ?? 1, finding.Column ?? 1);
        }
        var text = tree.GetText();
        var start = text.Lines[(finding.Line ?? 1) - 1].Start + (finding.Column ?? 1) - 1;
        return Location.Create(tree, new TextSpan(start, length));
    }

    static DiagnosticSeverity SeverityOf(FindingSeverity severity) => severity switch {
        FindingSeverity.Error => DiagnosticSeverity.Error,
        FindingSeverity.Info => DiagnosticSeverity.Info,
        _ => DiagnosticSeverity.Warning,
    };
}
