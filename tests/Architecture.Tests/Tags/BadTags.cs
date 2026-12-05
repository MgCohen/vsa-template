namespace TagTests;

using Umpire.Architecture;
using static TagTests.SampleTags;

public static class BadTags {
    public static class Clash {
        public sealed record Sealed : TypeTag;
    }

    public sealed class Plain : ITag;

    public abstract record Outer : TypeTag;

    public abstract record Inner : Outer;

    public sealed record Deep : Inner;

    public sealed record Weight(double Value) : TypeTag;

    public sealed record Unique(HashSet<string> Names) : TypeTag;

    public abstract record Size : TypeTag {
        public static Size Small { get; } = new Fixed(1);

        public static Size Big { get; } = new Fixed(2);

        sealed record Fixed(int Value) : Size;
    }

    public record Red : TypeTag;

    public sealed record DarkRed : Red;

    public sealed record Checked(string Name) : TypeTag {
        public string Name { get; } = Name.Length > 0 ? Name : throw new ArgumentException("no name", nameof(Name));
    }
}
