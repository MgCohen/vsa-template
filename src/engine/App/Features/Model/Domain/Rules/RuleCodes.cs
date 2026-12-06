namespace Umpire.CheckModel;

public static class RuleCodes {
    public const string MissingReference = "UMP020205";
    public const string BadFolderAlias = "UMP020206";
    public const string WrongTrait = "UMP020303";
    public const string CoveredBlock = "UMP020401";
    public const string EmptyBlockPlace = "UMP020402";

    public static IReadOnlyList<string> All { get; } = [
        WrongTrait, CoveredBlock, EmptyBlockPlace,
    ];
}
