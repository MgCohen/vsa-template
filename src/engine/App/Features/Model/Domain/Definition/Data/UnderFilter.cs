namespace Umpire.CheckModel;

public sealed record UnderFilter(string Type, int Concept) : IPartFilter {
    public const string Under = "under";

    public static readonly IReadOnlyList<string> Words = [Under];
}
