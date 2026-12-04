namespace Umpire.CheckModel;

public sealed record MatchVerb(string Type, int Concept, IReadOnlyList<IModifier> Modifiers, IReadOnlyList<IFilter> Filters) : IVerb {
    public const string Match = "match";

    public static readonly IReadOnlyList<string> Words = [Match];

    public bool IsReverse => Modifiers.Any(m => m.Type == Modifier.Reverse);
}
