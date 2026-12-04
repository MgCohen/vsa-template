namespace Umpire.CheckModel;

public sealed record Limit(string Type, int Value) : ILimit {
    public const string AtLeast = "atLeast";
    public const string AtMost = "atMost";
    public const string Exactly = "exactly";

    public static readonly IReadOnlyList<string> Words = [AtLeast, AtMost, Exactly];
}
