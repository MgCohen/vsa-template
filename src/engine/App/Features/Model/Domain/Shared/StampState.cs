namespace Umpire.CheckModel;

public sealed record StampState(
    string File, string Path, StampRecord? Saved, string Definition, IReadOnlyList<StampText> Facts,
    IReadOnlyList<StampText> Configs);
