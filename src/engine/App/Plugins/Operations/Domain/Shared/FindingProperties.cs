namespace Operations.Domain.Shared;

// The Umpire fields of a finding as flat text properties, for the diagnostic of a code fix in the IDE. The keys use the
// names of the SARIF property bag "umpire" (umpire.part, umpire.data.trait). They have only the fields that a fix uses:
// no block and no lowered severity. umpire.exact is true if the finding has an exact span (a length); the file does not
// have it.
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
