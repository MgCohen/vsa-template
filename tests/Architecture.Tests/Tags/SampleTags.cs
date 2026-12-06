namespace TagTests;

using Umpire.Architecture;

public static class SampleTags {
    public abstract record SampleTypeTag : Tag<SampleTypeTag>;

    public abstract record PartTag : Tag<PartTag>;

    public abstract record UseTag : PartTag {
        public static TagSet<UseTag> operator &(UseTag a, UseTag b) => new TagSet<UseTag>().Add(a).Add(b);
    }

    public sealed record Sealed : SampleTypeTag;

    public abstract record Feature : SampleTypeTag;

    public sealed record Billing : Feature;

    public sealed record Auth : Feature;

    public sealed record Mutable(IReadOnlyList<string> Members) : SampleTypeTag;

    public sealed record Bounds(int[] Sizes, IReadOnlyList<bool> Flags, string[] Names) : SampleTypeTag;

    public abstract record Gate : UseTag {
        public static Gate Open { get; } = new OpenValue();

        public static Gate Closed { get; } = new ClosedValue();

        sealed record OpenValue : Gate;

        sealed record ClosedValue : Gate;
    }

    public abstract record Reach : UseTag {
        public static Reach Self { get; } = new SelfValue();

        public static Reach WithChildren { get; } = new WithChildrenValue();

        sealed record SelfValue : Reach;

        sealed record WithChildrenValue : Reach;
    }

    public abstract record Kind : SampleTypeTag {
        public static Kind Class { get; } = new ClassValue();

        public static Kind Struct { get; } = new StructValue();

        public static Kind Interface { get; } = new InterfaceValue();

        sealed record ClassValue : Kind;

        sealed record StructValue : Kind;

        sealed record InterfaceValue : Kind;
    }

    public sealed record Self : UseTag;

    public sealed record Required : PartTag;
}
