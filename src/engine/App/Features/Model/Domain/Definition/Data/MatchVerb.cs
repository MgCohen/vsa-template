namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record MatchVerb(string Type, int Concept, IReadOnlyTagSet<DataTag> Tags, IReadOnlyList<IFilter> Filters) : IVerb {
    public const string Match = "match";

    public static readonly IReadOnlyList<string> Words = [Match];

    public bool IsReverse => Tags.Has<DataTag.Reverse>();
}
