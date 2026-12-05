namespace Umpire.CheckModel;

public sealed record UnderFilter(string Type, int Concept, IReadOnlyList<IModifier> Modifiers) : IPartFilter {
    public const string Under = "under";

    public static readonly IReadOnlyList<string> Words = [Under];

    public bool IsNot => Modifiers.Any(m => m.Type == Modifier.Not);
}
