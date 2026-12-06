namespace Jobs.Domain;

using Operations.Domain.Shared;
using Umpire.Architecture;
using Umpire.Vsa.Domain;

// The findings file of one check run: a subset of SARIF 2.1.0 (https://docs.oasis-open.org/sarif/sarif/v2.1.0/).
// The Umpire fields of a finding are in the property bag of each result, under the key "umpire".
public sealed class SarifLog : Entity<string> {
    public const string FileId = "findings";
    public const string SarifVersion = "2.1.0";
    public const string RootId = "ROOT";

    public SarifLog(string version, IReadOnlyList<Run> runs) {
        Id = FileId;
        Version = version;
        Runs = runs;
    }

    public string Version { get; }

    public IReadOnlyList<Run> Runs { get; }

    public sealed record Run(
        Tool Tool, IReadOnlyDictionary<string, ArtifactLocation> OriginalUriBaseIds, IReadOnlyList<Result> Results,
        RunProperties? Properties = null);

    public sealed record RunProperties(RunUmpire Umpire);

    // Blocks: the stamp of each block that the run checked or replayed, by its folder relative to the root.
    public sealed record RunUmpire(IReadOnlyDictionary<string, string> Blocks);

    public sealed record Tool(Driver Driver);

    public sealed record Driver(string Name, string? Version, IReadOnlyList<Rule> Rules);

    public sealed record Rule(string Id, Configuration DefaultConfiguration);

    public sealed record Configuration(string Level);

    public sealed record Message(string Text);

    public sealed record Result(
        string RuleId, string Level, Message Message, IReadOnlyList<Location>? Locations, ResultProperties Properties);

    public sealed record Location(PhysicalLocation? PhysicalLocation, IReadOnlyList<LogicalLocation>? LogicalLocations);

    public sealed record PhysicalLocation(ArtifactLocation ArtifactLocation, Region? Region);

    public sealed record ArtifactLocation(string Uri, string? UriBaseId = null);

    public sealed record Region(int StartLine, int? StartColumn, int? CharLength);

    public sealed record LogicalLocation(string FullyQualifiedName, string Kind);

    public sealed record ResultProperties(Umpire Umpire);

    // Block: the block folder, relative to the root of the run. Subject and Target: the TypeRef text, with the assembly.
    public sealed record Umpire(
        FindingKind Kind, TypeRef? Subject, TypeRef? Target, string? Rule, string? Part, string? Instance, string? Block,
        Lowered? Lowered, IReadOnlyDictionary<string, string>? Data);
}
