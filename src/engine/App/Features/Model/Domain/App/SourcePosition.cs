namespace Umpire.CheckModel;

public sealed record SourcePosition(int Line, int Column) {
    public static SourcePosition None { get; } = new(0, 0);
}
