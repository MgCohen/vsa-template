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

    public abstract record Boundary : DataTag {
        public static Boundary Open { get; } = new OpenValue();

        public static Boundary Closed { get; } = new ClosedValue();

        sealed record OpenValue : Boundary;

        sealed record ClosedValue : Boundary;
    }

    public abstract record SameConcept : DataTag {
        public static SameConcept Yes { get; } = new YesValue();

        public static SameConcept No { get; } = new NoValue();

        sealed record YesValue : SameConcept;

        sealed record NoValue : SameConcept;
    }

    public abstract record Depth : DataTag {
        public static Depth Self { get; } = new SelfValue();

        public static Depth WithChildren { get; } = new WithChildrenValue();

        sealed record SelfValue : Depth;

        sealed record WithChildrenValue : Depth;
    }

    public abstract record Access : DataTag {
        public static Access Internal { get; } = new InternalValue();

        public static Access Public { get; } = new PublicValue();

        sealed record InternalValue : Access;

        sealed record PublicValue : Access;
    }

    public abstract record Required : DataTag {
        public static Required Yes { get; } = new YesValue();

        public static Required No { get; } = new NoValue();

        sealed record YesValue : Required;

        sealed record NoValue : Required;
    }
}
