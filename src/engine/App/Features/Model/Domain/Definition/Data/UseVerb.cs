namespace Umpire.CheckModel;

public sealed record UseVerb(string Type, Selection Selection, IReadOnlyList<IModifier> Modifiers) : IVerb {
    public const string Use = "use";

    public static readonly IReadOnlyList<string> Words = [Use];

    public Permission Permission => Modifiers.Any(m => m.Type == Modifier.Deny) ? Permission.Deny : Permission.Allow;
}
