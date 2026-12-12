namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record AreVerb(string Type, TraitTerm Trait) : IVerb {
    public const string Are = "are";

    public static readonly IReadOnlyList<string> Words = [Are];
}
