namespace TagTests;

using static TagTests.SampleTags;

public static class BadTags {
    public sealed record Weight(double Value) : TypeTag;

    public sealed record Unique(HashSet<string> Names) : TypeTag;
}
