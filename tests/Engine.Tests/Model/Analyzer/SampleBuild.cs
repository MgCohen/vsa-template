namespace CheckModel.Tests;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Umpire.CheckModel;
using UmpireEngine;

sealed class SampleBuild : IDisposable {
    const string CodeFindings = "UMP01";
    const string UmpireConfigFile = ".umpireconfig";

    static readonly ImmutableArray<MetadataReference> runtime = [..
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(f => Path.GetFileName(f).StartsWith("System.", StringComparison.Ordinal) || Path.GetFileName(f) is "netstandard.dll")
            .Select(f => MetadataReference.CreateFromFile(f))];

    readonly TempState temp = new();

    public SampleBuild(params string[] projects) {
        Save(Samples.Layers, Samples.Settings(projects.Length > 0 ? projects : ["Sample"]));
    }

    public string Block => temp.Block;
    public StateFolder State => temp.State;
    public Dictionary<string, string> Options { get; } = new() { ["build_property.UmpireSaveSnapshot"] = "true" };
    public List<AdditionalText> AdditionalFiles { get; } = [];

    public string Config(string text) {
        var file = Write(UmpireConfigFile, text);
        AdditionalFiles.Add(new SampleFile(file));
        return file;
    }

    public void Save(Definition definition, BlockSettings? settings = null) => State.Save(definition, settings ?? State.ReadBlock());

    public string Write(string path, string text) {
        var file = Path.Combine(Block, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }

    public CSharpCompilation Compile(string project, params string[] paths) => Compile(project, [], paths);

    public CSharpCompilation Compile(string project, IReadOnlyList<Compilation> references, params string[] paths) => CSharpCompilation.Create(
        project,
        paths.Select(path => Path.Combine(Block, path)).Select(file => {
            using var stream = File.OpenRead(file);
            return CSharpSyntaxTree.ParseText(SourceText.From(stream, checksumAlgorithm: SourceHashAlgorithm.Sha256), path: file);
        }),
        [.. runtime, .. references.Select(r => r.ToMetadataReference())],
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    public IReadOnlyList<Diagnostic> Analyze(Compilation compilation) {
        var options = new AnalyzerOptions([.. AdditionalFiles], new SampleOptions(Options));
        var run = compilation.WithAnalyzers([new EngineAnalyzer()], options);
        var diagnostics = run.GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult();
        Assert.That(diagnostics.Where(d => d.Id == "AD0001"), Is.Empty);
        return [.. diagnostics.Where(d => !d.Id.StartsWith(CodeFindings, StringComparison.Ordinal))];
    }

    public Snapshot Saved(string project = "Sample") => SnapshotText.Read(File.ReadAllText(State.SnapshotFile(project)));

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
