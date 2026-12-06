namespace Umpire.CheckModel.Arch;

public sealed record SourceScope(
    string Block,
    Inputs Inputs,
    IReadOnlyList<LoadedFacts> Loaded,
    IReadOnlyList<LoadedFacts> Saved,
    Func<string, bool> IsIgnored);
