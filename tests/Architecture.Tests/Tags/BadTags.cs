namespace TagTests;

using Umpire.Architecture;
using static TagTests.SampleTags;

public static class BadTags {
    internal static ITag MakeHidden() => new Hidden();

    public static class Clash {
        public sealed record Sealed : SampleTypeTag;
    }

    public sealed class Plain : ITag;

    public abstract record Outer : SampleTypeTag;

    public abstract record Inner : Outer;

    public sealed record Deep : Inner;

    public sealed record Weight(double Value) : SampleTypeTag;

    public sealed record Unique(HashSet<string> Names) : SampleTypeTag;

    public abstract record Size : SampleTypeTag {
        public static Size Small { get; } = new Fixed(1);

        public static Size Big { get; } = new Fixed(2);

        sealed record Fixed(int Value) : Size;
    }

    public record Red : SampleTypeTag;

    public sealed record DarkRed : Red;

    public sealed record Note(string? Text) : SampleTypeTag;

    public sealed record Extra(string Name) : SampleTypeTag {
        public int Level { get; init; }
    }

    public sealed record Computed(IReadOnlyList<string> Names) : SampleTypeTag {
        public int Count => Names.Count;
    }

    public abstract record Mode : SampleTypeTag {
        public static readonly Mode Fast = new FastValue();

        sealed record FastValue : Mode;
    }

    public abstract record Shape : Tag<Shape> {
        public static Shape Default { get; } = new Round();
    }

    public sealed record Round : Shape;

    public sealed record Checked(string Name) : SampleTypeTag {
        public string Name { get; } = Name.Length > 0 ? Name : throw new ArgumentException("no name", nameof(Name));
    }

    internal sealed record Hidden : SampleTypeTag;
}
