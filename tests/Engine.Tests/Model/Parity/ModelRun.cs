using Tests.Shared;

namespace CheckModel.Tests;

using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Facts.Domain.Shared;
using Umpire.Architecture;
using Umpire.CheckModel.Export;
using Data = Umpire.CheckModel;

sealed partial class ModelRun : IDisposable {
    // The configuration of this test build. The compile uses the outputs of the references (BuildProjectReferences=false),
    // so it uses the configuration that built them, not the default Debug.
    static readonly string configuration =
        Path.GetFileName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

    readonly DllRun engine;
    readonly List<Data.StateFolder> states = [];

    public ModelRun(DllRun engine, params string[] otherProjects) {
        this.engine = engine;
        State = NewState();
        var own = engine.App.Select(dll => dll.Name).Except(otherProjects).ToList();
        var others = otherProjects.Length == 0 ? [] : new[] { NewState() };
        var definition = DefinitionExport.Of(new ResolvedArchitecture(engine.Definition));
        var input = engine.Input(own) with { OtherStates = others };
        State.Save(definition, BlockExport.Of(State, input) with { Mode = Data.CheckMode.Error });
        foreach (var other in others) {
            other.Save(definition, BlockExport.Of(other, input with { Projects = otherProjects, OtherStates = [] }) with { Mode = Data.CheckMode.Error });
        }
        foreach (var library in engine.Libraries) {
            foreach (var state in states) {
                state.SaveLibrary(library);
            }
        }
        var compiles = InBuildOrder(engine.App)
            .Select(dll => new ProjectCompile(
                DllRun.ProjectOf(engine.Block, dll.Name), dll.Name, otherProjects.Contains(dll.Name) ? others[0] : State))
            .ToList();
        for (var pass = engine.App.Count > 1 ? 0 : 1; pass < 2; pass++) {
            var output = Compile(compiles);
            if (pass == 1) {
                Read(output);
            }
        }
    }

    public Data.StateFolder State { get; }

    public List<Data.Finding> Diagnostics { get; } = [];

    public void Dispose() {
        foreach (var state in states) {
            TempFolder.Delete(state.Folder);
        }
    }

    static List<BinDll> InBuildOrder(IReadOnlyList<BinDll> dlls) {
        var left = dlls.OrderBy(dll => dll.Name, StringComparer.Ordinal).ToList();
        var ordered = new List<BinDll>();
        while (left.Count > 0) {
            var next = left.FirstOrDefault(dll => !dll.References.Any(name => left.Any(other => other.Name == name)))
                ?? left[0];
            ordered.Add(next);
            left.Remove(next);
        }
        return ordered;
    }

    [GeneratedRegex(@"^\s*(?<file>[^(\r\n]+)\((?<line>\d+),(?<column>\d+)\): (?<severity>error|warning) (?<code>UMP02\d+): (?<text>.*) \[[^\]]+\]\s*$",
        RegexOptions.Multiline)]
    private static partial Regex DiagnosticLine();

    Data.StateFolder NewState() {
        var state = Data.StateFolder.At(TempFolder.Create());
        states.Add(state);
        return state;
    }

    static string Compile(IReadOnlyList<ProjectCompile> compiles) {
        var folder = TempFolder.Create();
        try {
            var calls = compiles.Select((compile, index) => new XElement("MSBuild",
                new XAttribute("Projects", compile.Project),
                new XAttribute("Targets", "Compile"),
                new XAttribute("ContinueOnError", "true"),
                new XAttribute("Properties",
                    $"IntermediateOutputPath={Path.Combine(folder, index.ToString(CultureInfo.InvariantCulture))}/obj/;"
                    + $"UmpireCheckState={compile.State.Folder}")));
            var traversal = Path.Combine(folder, "compile.proj");
            new XDocument(new XElement("Project", new XElement("Target", new XAttribute("Name", "Build"), calls))).Save(traversal);
            var result = Dotnet.Run(Repo.Root, null,
                "msbuild", traversal, "-nologo", $"-p:Configuration={configuration}", "-p:BuildProjectReferences=false", "-p:UmpireCheck=false", "-p:ProduceReferenceAssembly=false",
                $"-p:CustomAfterMicrosoftCommonTargets={Repo.Path("tests", "Engine.Tests", "Model", "Parity", "Inject.targets")}");
            foreach (var compile in compiles) {
                Assert.That(compile.State.SnapshotFile(compile.Name), Does.Exist, result.Output);
            }
            return result.Output;
        } finally {
            TempFolder.Delete(folder);
        }
    }

    void Read(string output) {
        string[] codes = ["AD0001", Data.DataCodes.NoModel, Data.DataCodes.NoSnapshot, Data.DataCodes.OldSnapshot, Data.DataCodes.NotSaved];
        Assert.That(codes.Where(code => output.Contains(code)), Is.Empty, output);
        Diagnostics.AddRange(DiagnosticLine().Matches(output).Select(m => new Data.Finding(
            m.Groups["code"].Value,
            m.Groups["severity"].Value == "error" ? Data.Severity.Error : Data.Severity.Warning,
            m.Groups["text"].Value, m.Groups["file"].Value, int.Parse(m.Groups["line"].Value), int.Parse(m.Groups["column"].Value))).Distinct());
    }

    sealed record ProjectCompile(string Project, string Name, Data.StateFolder State);
}
