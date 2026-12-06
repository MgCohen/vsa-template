namespace CheckModel.Tests;

using System.Collections.Immutable;
using Facts.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using StateHelpers;
using Umpire.CheckModel;
using Umpire.Config;
using UmpireEngine;

// A block in a temp folder with the State/ layout: .umpireconfig names the architecture, State/Definitions/ holds its
// file, and the analyzer writes State/Facts/.
sealed class SampleBuild : IDisposable {
    public const string DefinitionName = "Sample.Layers";
    const string CodeFindings = "UMP01";
    const string UmpireConfigFile = ".umpireconfig";

    static readonly ImmutableArray<MetadataReference> runtime = [..
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(f => Path.GetFileName(f).StartsWith("System.", StringComparison.Ordinal) || Path.GetFileName(f) is "netstandard.dll")
            .Select(f => MetadataReference.CreateFromFile(f))];

    // P-6: the analyzer saves a facts file only for a compilation that references an Umpire assembly.
    static readonly MetadataReference umpire = CSharpCompilation.Create("Umpire").ToMetadataReference();

    readonly TempState temp = new();

    public SampleBuild(params string[] projects) {
        _ = projects;
        Save(Samples.Layers);
    }

    public string Block => temp.Block;
    public StateLayout Layout => new(Path.Combine(Block, "State"));
    public string DefinitionFile => Layout.DefinitionFile(DefinitionName);
    public string[] FactsFiles => Directory.Exists(Layout.Facts)
        ? [.. Directory.GetFiles(Layout.Facts).Where(f => f != FactsFileOf(SampleState.DefinitionProject))]
        : [];
    public Dictionary<string, string> Options { get; } = new() { ["build_property.UmpireSaveFacts"] = "true" };
    public List<AdditionalText> AdditionalFiles { get; } = [];

    public string Config(string text) {
        var file = Write(UmpireConfigFile, text);
        if (!AdditionalFiles.Any(f => f.Path == file)) {
            AdditionalFiles.Add(new SampleFile(file));
        }
        return file;
    }

    public void Save(Definition definition, CheckMode mode = CheckMode.Error, IReadOnlyList<string>? sources = null) {
        Config($"umpire.architecture = \"{DefinitionName}\"\numpire.check.mode = \"{mode}\"\n");
        SampleState.Save(Layout.Folder, DefinitionName, definition, sources);
    }

    public void SaveFacts(ProjectFacts facts) =>
        FactsFile.Save(FactsFileOf(facts.Project), facts);

    public string FactsFileOf(string project) => Layout.FactsFile(project, null, null);

    public Report Check(CheckMode? mode = null) =>
        StateCheck.Run(StateFiles.Of(Block)!, new StateInput(Block) { Mode = mode }, new BlockFolderSource(), ModelChecks.All);

    public string Write(string path, string text) {
        var file = Path.Combine(Block, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }

    public CSharpCompilation Compile(string project, params string[] paths) => Compile(project, [], paths);

    public bool ReferencesUmpire { get; set; } = true;

    // Unity: the trees have paths relative to the block, and the source resolver has the block as its base folder.
    public bool RelativePaths { get; set; }

    IEnumerable<MetadataReference> UmpireReference() => ReferencesUmpire ? [umpire] : [];

    public CSharpCompilation Compile(string project, IReadOnlyList<Compilation> references, params string[] paths) => CSharpCompilation.Create(
        project,
        paths.Select(path => Path.Combine(Block, path)).Select(file => {
            using var stream = File.OpenRead(file);
            return CSharpSyntaxTree.ParseText(SourceText.From(stream, checksumAlgorithm: SourceHashAlgorithm.Sha256),
                path: RelativePaths ? Path.GetRelativePath(Block, file) : file);
        }),
        [.. runtime, .. UmpireReference(), .. references.Select(r => r.ToMetadataReference())],
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable,
            sourceReferenceResolver: RelativePaths ? new SourceFileResolver([], Block) : null));

    public IReadOnlyList<Diagnostic> Analyze(Compilation compilation) {
        var options = new AnalyzerOptions([.. AdditionalFiles], new SampleOptions(Options));
        var run = compilation.WithAnalyzers([new EngineAnalyzer()], options);
        var diagnostics = run.GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult();
        Assert.That(diagnostics.Where(d => d.Id == "AD0001"), Is.Empty);
        return [.. diagnostics.Where(d => !d.Id.StartsWith(CodeFindings, StringComparison.Ordinal))];
    }

    public ProjectFacts Saved(string project = "Sample") => Read(FactsFileOf(project));

    public static ProjectFacts Read(string file) {
        var name = StateLayout.PartsOf(file);
        return FactsText.Read(File.ReadAllText(file), name.Project, name.Target);
    }

    public void Dispose() => temp.Dispose();

    sealed class SampleFile(string path) : AdditionalText {
        public override string Path { get; } = path;

        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(File.ReadAllText(Path));
    }

    sealed class SampleOptions(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptionsProvider {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new SampleConfig(values);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;
    }

    sealed class SampleConfig(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions {
        public override bool TryGetValue(string key, out string value) {
            value = values.GetValueOrDefault(key) ?? "";
            return values.ContainsKey(key);
        }
    }
}
