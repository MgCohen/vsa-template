namespace Umpire.CheckModel;

public abstract record DataTag : Umpire.Architecture.Tag {
    public sealed record Group : DataTag;

    public sealed record Block : DataTag;

    public sealed record BlockPlace : DataTag;

    public sealed record KernelRoot : DataTag;

    public sealed record Other : DataTag;

    public sealed record Reverse : DataTag;

    public sealed record OneKind : DataTag;

    public sealed record RequiredType(int Of) : DataTag;

    public sealed record NotRequiredType(int Of) : DataTag;

    public abstract record Use : DataTag {
        public static Use Allow { get; } = new AllowValue();

        public static Use Deny { get; } = new DenyValue();

        sealed record AllowValue : Use;

        sealed record DenyValue : Use;
    }

    public abstract record SameConcept : DataTag {
        public static SameConcept Yes { get; } = new YesValue();

        public static SameConcept No { get; } = new NoValue();

        sealed record YesValue : SameConcept;

        sealed record NoValue : SameConcept;
    }

    public abstract record Required : DataTag {
        public static Required Yes { get; } = new YesValue();

        public static Required No { get; } = new NoValue();

        sealed record YesValue : Required;

        sealed record NoValue : Required;
    }
}
