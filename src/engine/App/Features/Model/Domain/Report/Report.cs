namespace Umpire.CheckModel;

public sealed class Report {
    readonly List<Finding> findings = [];
    readonly Dictionary<string, string> metadata = new(StringComparer.Ordinal);
    CheckConfig config = CheckConfig.Of(CheckMode.Error);
    bool isBlockCurrent = true;

    internal Report() {
    }

    public bool IsComplete { get; private set; } = true;
    public bool Succeeded => Reason is null;
    public string? Reason { get; private set; }
    public IReadOnlyList<Finding> Findings => findings;
    public IReadOnlyDictionary<string, string> Metadata => metadata;
    public bool HasErrors => findings.Any(f => f.Severity == Severity.Error);
    public bool HasFindings => findings.Any(f => f.Severity != Severity.Info);

    public IReadOnlyList<string> Lines => [.. findings.Distinct()
        .OrderBy(f => f.File is not null)
        .ThenBy(f => f.File, StringComparer.Ordinal)
        .ThenBy(f => f.Line)
        .ThenBy(f => f.Column)
        .ThenBy(f => f.Code, StringComparer.Ordinal)
        .ThenBy(f => f.Text, StringComparer.Ordinal)
        .Select(f => f.ToString())];

    public static Report Of(Arch.CheckInput input) {
        var report = new Report();
        report.Use(input);
        return report;
    }

    public void Add(Finding finding) => findings.Add(finding);

    public void Add(string code, string text, string? file, int line, int column, bool isSure, TypeName? type) {
        if (config.SeverityOf(code, Severity.Error) is not { } severity) {
            return;
        }
        var isCertain = isSure && isBlockCurrent;
        if (!isCertain) {
            Doubt();
        }
        var shown = severity == Severity.Error && !isCertain ? Severity.Warning : severity;
        Add(new Finding(code, shown, text, file, line, column, type));
    }

    public void Doubt() => IsComplete = false;

    public void Use(Arch.CheckInput input) {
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
