namespace TagTests;

using Umpire.Architecture;
using static TagTests.SampleTags;

public static class BadTags {
    internal static ITag MakeHidden() => new Hidden();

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

    public sealed record Note(string? Text) : TypeTag;

    public sealed record Extra(string Name) : TypeTag {
        public int Level { get; init; }
    }

    public sealed record Computed(IReadOnlyList<string> Names) : TypeTag {
        public int Count => Names.Count;
    }

    public abstract record Mode : TypeTag {
        public static readonly Mode Fast = new FastValue();

        sealed record FastValue : Mode;
    }

    public abstract record Shape : Tag<Shape> {
        public static Shape Default { get; } = new Round();
    }

    public sealed record Round : Shape;

    public sealed record Checked(string Name) : TypeTag {
        public string Name { get; } = Name.Length > 0 ? Name : throw new ArgumentException("no name", nameof(Name));
    }

    internal sealed record Hidden : TypeTag;
}
