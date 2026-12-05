namespace Umpire.CheckModel;

public sealed record OnlyInVerb(string Type, Selection Selection) : IVerb {
    public const string OnlyIn = "onlyIn";

    public static readonly IReadOnlyList<string> Words = [OnlyIn];
}
