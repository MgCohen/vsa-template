namespace Operations.Domain.Shared;

using Umpire.Architecture;

// The one finding record of all jobs and checks. Only Code, Severity and Message are sure: each check fills the other
// fields that it knows. Subject: the type that the check examines. Rule: the text of the definition rule. Part and
// Instance: the part id and the folder of the subject. Target: the used or exposed type. Block: the block folder.
// Lowered: why Severity is lower than the severity of the code. Data: the fix data, with string keys.
public sealed record Finding(
    string Code, FindingSeverity Severity, string Message, string? File = null, int? Line = null, int? Column = null, int? Length = null,
    TypeRef? Subject = null) {
    public FindingKind Kind { get; init; } = FindingKind.Run;

    public string? Rule { get; init; }

    public string? Part { get; init; }

    public string? Instance { get; init; }

    public TypeRef? Target { get; init; }

    public string? Block { get; init; }

    public Lowered? Lowered { get; init; }

    public IReadOnlyDictionary<string, string>? Data { get; init; }

    // A finding with the given severity. It keeps the first severity in Lowered, if the new one is lower.
    public Finding Lower(FindingSeverity severity, string reason) =>
        Rank(severity) >= Rank(Severity) ? this : this with { Severity = severity, Lowered = Lowered ?? new(Severity, reason) };

    public bool Equals(Finding? other) =>
        other is not null && Code == other.Code && Severity == other.Severity && Message == other.Message && File == other.File
        && Line == other.Line && Column == other.Column && Length == other.Length && Subject == other.Subject && Kind == other.Kind
        && Rule == other.Rule && Part == other.Part && Instance == other.Instance && Target == other.Target && Block == other.Block
        && Lowered == other.Lowered && SameData(Data, other.Data);

    public override int GetHashCode() =>
        Hash(Code) ^ Hash(Message) ^ Hash(File) ^ (Line ?? 0) ^ ((Column ?? 0) << 16);

    static int Hash(string? text) => text is null ? 0 : StringComparer.Ordinal.GetHashCode(text);

    static int Rank(FindingSeverity severity) => severity switch {
        FindingSeverity.Error => 2,
        FindingSeverity.Warning => 1,
        _ => 0,
    };

    static bool SameData(IReadOnlyDictionary<string, string>? one, IReadOnlyDictionary<string, string>? other) =>
        one is null || other is null
            ? one is null && other is null
            : one.Count == other.Count && one.All(pair => other.TryGetValue(pair.Key, out var value) && value == pair.Value);
}
