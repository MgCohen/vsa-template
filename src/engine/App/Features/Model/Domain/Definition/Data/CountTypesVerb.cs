namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record CountTypesVerb(string Type, int Of, IReadOnlyTagSet<DataTag> Tags, IReadOnlyList<ILimit> Limits) : IVerb {
    public const string CountTypes = "countTypes";

    public static readonly IReadOnlyList<string> Words = [CountTypes];
}
