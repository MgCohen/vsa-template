namespace Umpire.CheckModel;

public sealed record CountVerb(string Type, int Concept, IReadOnlyList<IModifier> Modifiers, IReadOnlyList<ILimit> Limits) : IVerb {
    public const string Count = "count";

    public static readonly IReadOnlyList<string> Words = [Count];
}
