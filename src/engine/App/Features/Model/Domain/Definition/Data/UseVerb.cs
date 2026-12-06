namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record UseVerb(string Type, Selection Selection, IReadOnlyTagSet<DataTag> Tags) : IVerb {
    public const string Use = "use";

    public static readonly IReadOnlyList<string> Words = [Use];

    public Permission Permission => Tags.Has(DataTag.Use.Deny) ? Permission.Deny : Permission.Allow;
}
