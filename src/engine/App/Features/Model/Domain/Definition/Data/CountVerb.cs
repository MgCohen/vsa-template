namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record CountVerb(string Type, int Concept, IReadOnlyTagSet<DataTag> Tags, IReadOnlyList<ILimit> Limits) : IVerb {
    public const string Count = "count";

    public static readonly IReadOnlyList<string> Words = [Count];
}
