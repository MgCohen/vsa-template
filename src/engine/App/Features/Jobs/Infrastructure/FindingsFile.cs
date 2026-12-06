namespace Jobs.Infrastructure;

using System.Reflection;
using Facts.Infrastructure.Json;
using Jobs.Domain;
using Operations.Contracts.Requests;
using Operations.Domain.Shared;
using static Jobs.Domain.SarifLog;

// Writes and reads the findings file (findings.sarif). Root: the folder of the run. A path under the root is relative
// to the base id ROOT; another path is an absolute file URI.
public static class FindingsFile {
    public const string Name = SarifLog.FileId + Extension;
    const string Extension = ".sarif";
    const string ToolName = "Umpire";
    const string TypeKind = "type";
    const string Here = ".";

    // The path of --findings, else findings.sarif in the folder of --bin, if that folder exists. Else no file.
    public static string? PathOf(string findings, string bin) =>
        findings is { Length: > 0 } ? findings
            : bin is { Length: > 0 } && Directory.Exists(bin) ? Path.Combine(bin, Name)
            : null;

    // Blocks: the stamp of each checked block, by its full folder path.
    public static void Write(
        string path, string root, IReadOnlyList<Finding> findings, IReadOnlyDictionary<string, string>? blocks = null) {
        var repository = RepositoryOf(path);
        repository.Add(Of(root, findings, blocks ?? new Dictionary<string, string>()));
        repository.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
    }

    public static IReadOnlyList<Finding>? Read(string path) => ReadSaved(path)?.Findings;

    public static SavedFindings? ReadSaved(string path) {
        if (RepositoryOf(path).Read(path) is not { Runs.Count: > 0 } log) {
            return null;
        }
        var run = log.Runs[0];
        var root = RootOf(run);
        var blocks = run.Properties?.Umpire.Blocks ?? new Dictionary<string, string>();
        return new SavedFindings(
            [.. run.Results.Select(r => FindingOf(root, r))],
            blocks.ToDictionary(
                pair => PathOf(root, new ArtifactLocation(pair.Key, RootId)), pair => pair.Value, StringComparer.OrdinalIgnoreCase));
    }

    public static SarifLog Of(string root, IReadOnlyList<Finding> findings, IReadOnlyDictionary<string, string> blocks) {
        var rules = findings.GroupBy(f => f.Code, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new Rule(g.Key, new Configuration(LevelOf(g.First().Lowered?.From ?? g.First().Severity))));
        var baseIds = new Dictionary<string, ArtifactLocation> { [RootId] = new(new Uri(Folder(root)).AbsoluteUri) };
        return new SarifLog(SarifVersion, [
            new Run(new Tool(new Driver(ToolName, VersionOf(), [.. rules])), baseIds, [.. findings.Select(f => ResultOf(root, f))],
                new RunProperties(new RunUmpire(new SortedDictionary<string, string>(
                    blocks.ToDictionary(pair => LocationOf(root, pair.Key).Uri, pair => pair.Value), StringComparer.Ordinal)))),
        ]);
    }

    static JsonFileRepository<SarifLog, string> RepositoryOf(string path) {
        var full = Path.GetFullPath(path);
        var stem = Path.GetFileNameWithoutExtension(full);
        return JsonFiles.Default.In<SarifLog, string>(Path.GetDirectoryName(full)!, Path.GetExtension(full), _ => stem);
    }

    static Result ResultOf(string root, Finding finding) {
        var logical = finding.Subject is { } subject ? new[] { new LogicalLocation(subject.FullName, TypeKind) } : null;
        var region = finding.Line is { } line ? new Region(line, finding.Column ?? 1, finding.Length) : null;
        var physical = finding.File is { } file ? new PhysicalLocation(LocationOf(root, file), region) : null;
        var locations = physical is null && logical is null ? null : new[] { new Location(physical, logical) };
        var block = finding.Block is { } folder ? LocationOf(root, folder).Uri : null;
        var umpire = new Umpire(finding.Kind, finding.Subject, finding.Target, finding.Rule, finding.Part, finding.Instance, block,
            finding.Lowered, finding.Data);
        return new Result(finding.Code, LevelOf(finding.Severity), new Message(finding.Message), locations, new ResultProperties(umpire));
    }

    static string RootOf(Run run) =>
        run.OriginalUriBaseIds.TryGetValue(RootId, out var location) ? new Uri(location.Uri).LocalPath : "";

    static Finding FindingOf(string root, Result result) {
        var physical = result.Locations is { Count: > 0 } locations ? locations[0].PhysicalLocation : null;
        var region = physical?.Region;
        var umpire = result.Properties.Umpire;
        return new Finding(result.RuleId, SeverityOf(result.Level), result.Message.Text,
            physical is null ? null : PathOf(root, physical.ArtifactLocation), region?.StartLine, region?.StartColumn, region?.CharLength,
            umpire.Subject) {
            Kind = umpire.Kind,
            Target = umpire.Target,
            Rule = umpire.Rule,
            Part = umpire.Part,
            Instance = umpire.Instance,
            Block = umpire.Block is { } block ? PathOf(root, new ArtifactLocation(block, RootId)) : null,
            Lowered = umpire.Lowered,
            Data = umpire.Data,
        };
    }

    static ArtifactLocation LocationOf(string root, string path) {
        var folder = Folder(root);
        var full = Path.GetFullPath(path);
        if ((full + Path.DirectorySeparatorChar).Equals(folder, StringComparison.OrdinalIgnoreCase)) {
            return new ArtifactLocation(Here, RootId);
        }
        return full.StartsWith(folder, StringComparison.OrdinalIgnoreCase)
            ? new ArtifactLocation(full.Substring(folder.Length).Replace(Path.DirectorySeparatorChar, '/'), RootId)
            : new ArtifactLocation(new Uri(full).AbsoluteUri);
    }

    static string PathOf(string root, ArtifactLocation location) => location.UriBaseId == RootId
        ? Path.GetFullPath(Path.Combine(root, location.Uri.Replace('/', Path.DirectorySeparatorChar)))
        : new Uri(location.Uri).LocalPath;

    static string Folder(string root) => Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
        + Path.DirectorySeparatorChar;

    static string LevelOf(FindingSeverity severity) => severity switch {
        FindingSeverity.Error => "error",
        FindingSeverity.Warning => "warning",
        _ => "note",
    };

    static FindingSeverity SeverityOf(string level) => level switch {
        "error" => FindingSeverity.Error,
        "warning" => FindingSeverity.Warning,
        _ => FindingSeverity.Info,
    };

    static string? VersionOf() =>
        typeof(FindingsFile).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
}
