namespace Umpire.CheckModel;

public sealed record PartTag(string Type) : IPartTag {
    public const string Group = "group";
    public const string Block = "block";
    public const string BlockPlace = "block-place";
    public const string KernelRoot = "kernel-root";

    public static readonly IReadOnlyList<string> Words = [Group, Block, BlockPlace, KernelRoot];
}
