namespace Jobs.Infrastructure;

using System.Reflection;
using Facts.Infrastructure.Json;
using Jobs.Domain;
using Operations.Contracts.Requests;
using Operations.Domain.Shared;
using Umpire.IO;
using static Jobs.Domain.SarifLog;

// Writes and reads the findings file (findings.sarif). Root: the folder of the run. A path under the root is relative
// to the base id ROOT; another path is an absolute file URI.
public static class FindingsFile {
    public const string Name = SarifLog.FileId + Extension;
    const string Extension = ".sarif";
    const string ToolName = "Umpire";
    const string TypeKind = "type";
    const string Here = ".";
    const string FileScheme = "file:";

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

    // Null: no file, or a file that is not an Umpire findings file.
    public static IReadOnlyList<Finding>? Read(string path) => ReadSaved(path, null)?.Findings;

    // Root: the root of the current run. The read uses it only if the root that the file stores does not exist, for
    // example after the clone moved. So two jobs with other folders and one findings file keep their block keys.
    public static SavedFindings? ReadSaved(string path, string? root) {
        if (RepositoryOf(path).Read(path) is not { Runs.Count: > 0 } log) {
            return null;
        }
        var run = log.Runs[0];
        // A SARIF file of another tool has no base id ROOT or no Umpire fields: it is not a cache.
        if (!run.OriginalUriBaseIds.ContainsKey(RootId) || run.Results.Any(r => r.Properties?.Umpire is null)) {
            return null;
        }
        var stored = RootOf(run);
        root = root is null || Directory.Exists(stored) ? stored : root;
        var blocks = run.Properties?.Umpire.Blocks ?? new Dictionary<string, string>();
        return new SavedFindings(
            [.. run.Results.Select(r => FindingOf(root, r))],
            blocks.ToDictionary(pair => FolderOf(root, pair.Key), pair => pair.Value, PathText.Comparer));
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
        var region = finding.Line is { } line ? new Region(line, finding.Column, finding.Length) : null;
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
            Block = umpire.Block is { } block ? FolderOf(root, block) : null,
            Lowered = umpire.Lowered,
            Data = umpire.Data,
        };
    }

    // A path under the root: an escaped relative URI with the base id ROOT. Another path: an absolute file URI.
    static ArtifactLocation LocationOf(string root, string path) {
        var folder = Folder(root);
        var full = Path.GetFullPath(path);
        if (PathText.Equal(full + Path.DirectorySeparatorChar, folder)) {
            return new ArtifactLocation(Here, RootId);
        }
        if (!full.StartsWith(folder, PathText.Comparison)) {
            return new ArtifactLocation(new Uri(full).AbsoluteUri);
        }
        var parts = full.Substring(folder.Length).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return new ArtifactLocation(string.Join("/", parts.Select(Uri.EscapeDataString)), RootId);
    }

    static string PathOf(string root, ArtifactLocation location) => location.UriBaseId == RootId
        ? PathText.Full(Path.Combine(root, Uri.UnescapeDataString(location.Uri).Replace('/', Path.DirectorySeparatorChar)))
        : new Uri(location.Uri).LocalPath;

    // The text of a block folder: a relative URI under the root, or an absolute file URI.
    static string FolderOf(string root, string text) =>
        PathOf(root, text.StartsWith(FileScheme, StringComparison.Ordinal) ? new ArtifactLocation(text) : new ArtifactLocation(text, RootId));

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
