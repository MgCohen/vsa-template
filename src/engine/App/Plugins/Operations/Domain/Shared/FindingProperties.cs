namespace Operations.Domain.Shared;

// The Umpire fields of a finding as flat text properties, for the diagnostic of a code fix in the IDE. The keys are the
// paths of the SARIF property bag "umpire" (umpire.part, umpire.data.trait), so a fix reads the same keys in the IDE and
// in the findings file.
public static class FindingProperties {
    const string Prefix = "umpire.";
    const string DataPrefix = Prefix + "data.";

    public static IReadOnlyDictionary<string, string> Of(Finding finding) {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal) {
            [Prefix + "kind"] = finding.Kind.ToString(),
            [Prefix + "exact"] = finding.Length is null ? "false" : "true",
        };
        Add(properties, "subject", finding.Subject?.ToString());
        Add(properties, "target", finding.Target?.ToString());
        Add(properties, "rule", finding.Rule);
        Add(properties, "part", finding.Part);
        Add(properties, "instance", finding.Instance);
        foreach (var pair in finding.Data ?? new Dictionary<string, string>()) {
            properties[DataPrefix + pair.Key] = pair.Value;
        }
        return properties;
    }

    static void Add(Dictionary<string, string> properties, string name, string? value) {
        if (value is not null) {
            properties[Prefix + name] = value;
        }
    }
}
