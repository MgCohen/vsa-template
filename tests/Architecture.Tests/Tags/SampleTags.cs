namespace TagTests;

using Umpire.Architecture;

public static class SampleTags {
    public abstract record TypeTag : Tag<TypeTag>;

    public abstract record PartTag : Tag<PartTag>;

    public abstract record UseTag : PartTag {
        public static TagSet<UseTag> operator &(UseTag a, UseTag b) => new TagSet<UseTag>().Add(a).Add(b);
    }

    public sealed record Sealed : TypeTag;

    public abstract record Feature : TypeTag;

    public sealed record Billing : Feature;

    public sealed record Auth : Feature;

    public sealed record Mutable(IReadOnlyList<string> Members) : TypeTag;

    public abstract record Gate : UseTag {
        public static Gate Open { get; } = new OpenValue();

        public static Gate Closed { get; } = new ClosedValue();

        sealed record OpenValue : Gate;

        sealed record ClosedValue : Gate;
    }

    public sealed record Self : UseTag;

    public sealed record Required : PartTag;
}
