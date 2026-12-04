namespace Umpire.Architecture;

internal sealed record MatchKey(Type? Concept, bool IsReverse, Type Taken, Type? Group) {
    public static MatchKey Of(Match match) => new(match.Part.Concept?.GetType(), match.IsReverse, match.Taken, match.Group);
}
