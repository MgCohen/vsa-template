namespace Operations.Domain.Shared;

public static class LoweredReason {
    // The check mode Warn makes each error a warning.
    public const string Mode = "mode";

    // Old or missing facts make an error of a rule a warning.
    public const string OldFacts = "old-facts";
}
