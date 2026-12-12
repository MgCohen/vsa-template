namespace Umpire.CheckModel;

using Operations.Domain.Shared;

public sealed class Report {
    readonly List<Finding> findings = [];
    readonly Dictionary<string, string> metadata = new(StringComparer.Ordinal);
    CheckConfig config = CheckConfig.Of(ReportMode.Error);
    bool isBlockCurrent = true;

    internal Report() {
    }

    public bool IsComplete { get; private set; } = true;
    public bool Succeeded => Reason is null;
    public string? Reason { get; private set; }
    public IReadOnlyList<Finding> Findings => findings;
    public IReadOnlyDictionary<string, string> Metadata => metadata;
    public bool HasErrors => findings.Any(f => f.Severity == FindingSeverity.Error);
    public bool HasFindings => findings.Any(f => f.Severity != FindingSeverity.Info);

    public static Report Of(CheckInput input) {
        var report = new Report();
        report.Use(input);
        return report;
    }

    public void Add(Finding finding) => findings.Add(finding);

    // A finding of a rule check. Its severity is the default of the code: the report applies umpire.<code>.severity,
    // the mode, and the doubt of old facts (isSure false, or an old block).
    public void Add(Finding finding, bool isSure) {
        if (config.Apply(finding with { Kind = FindingKind.Rule }) is not { } applied) {
            return;
        }
        if (!isSure || !isBlockCurrent) {
            Doubt();
            applied = applied.Lower(FindingSeverity.Warning, LoweredReason.OldFacts);
        }
        Add(applied);
    }

    public void Doubt() => IsComplete = false;

    public void Use(CheckInput input) {
        config = input.Model.Inputs.Config;
        isBlockCurrent = input.Trust.IsBlockCurrent;
    }

    public void Describe(string name, string value) => metadata[name] = value;

    public void Fail(string reason) => Reason ??= reason;

    public void Join(Report other) {
        var known = new HashSet<Finding>(findings);
        findings.AddRange(other.findings.Where(known.Add));
        foreach (var pair in other.metadata.Where(pair => !metadata.ContainsKey(pair.Key))) {
            metadata[pair.Key] = pair.Value;
        }
        if (!other.IsComplete) {
            Doubt();
        }
        if (other.Reason is { } reason) {
            Fail(reason);
        }
    }
}
