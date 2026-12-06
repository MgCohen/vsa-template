namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record InFilter(string Type, int Concept, IReadOnlyTagSet<DataTag> Tags) : IPairFilter {
    public const string In = "in";

    public static readonly IReadOnlyList<string> Words = [In];

    public bool IsOther => Tags.Has<DataTag.Other>();
}
