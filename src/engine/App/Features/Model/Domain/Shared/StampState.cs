namespace Umpire.CheckModel;

public sealed record StampState(
    string File, string Path, StampRecord? Saved, bool HasState, string Definition, IReadOnlyList<StampInput> Facts,
    IReadOnlyList<StampInput> Configs);
