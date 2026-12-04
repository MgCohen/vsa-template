namespace Umpire.CheckModel;

public sealed record AreVerb(string Type, ITraitTag Trait) : IVerb {
    public const string Are = "are";

    public static readonly IReadOnlyList<string> Words = [Are];
}
