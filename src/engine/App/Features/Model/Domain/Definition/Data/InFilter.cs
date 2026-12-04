namespace Umpire.CheckModel;

public sealed record InFilter(string Type, int Concept, IReadOnlyList<IModifier> Modifiers) : IPairFilter {
    public const string In = "in";

    public static readonly IReadOnlyList<string> Words = [In];

    public bool IsOther => Modifiers.Any(m => m.Type == Modifier.Other);
}
