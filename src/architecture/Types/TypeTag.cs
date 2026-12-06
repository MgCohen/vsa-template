namespace Umpire.Architecture;

using System.Collections.Generic;

public abstract record TypeTag : Tag {
    public sealed record Abstract : TypeTag;

    public sealed record Static : TypeTag;

    public sealed record Sealed : TypeTag;

    public sealed record Record : TypeTag;

    public sealed record Partial : TypeTag;

    public sealed record ReadOnly : TypeTag;

    public sealed record RefLike : TypeTag;

    public sealed record Mutable(IReadOnlyList<string> Members) : TypeTag;

    public abstract record Kind : TypeTag {
        public static Kind Class { get; } = new ClassValue();

        public static Kind Struct { get; } = new StructValue();

        public static Kind Interface { get; } = new InterfaceValue();

        public static Kind Enum { get; } = new EnumValue();

        public static Kind Delegate { get; } = new DelegateValue();

        sealed record ClassValue : Kind {
            public override string ToString() => nameof(Class);
        }

        sealed record StructValue : Kind {
            public override string ToString() => nameof(Struct);
        }

        sealed record InterfaceValue : Kind {
            public override string ToString() => nameof(Interface);
        }

        sealed record EnumValue : Kind {
            public override string ToString() => nameof(Enum);
        }

        sealed record DelegateValue : Kind {
            public override string ToString() => nameof(Delegate);
        }
    }

    public abstract record Visibility : TypeTag {
        public static Visibility Public { get; } = new PublicValue();

        public static Visibility Internal { get; } = new InternalValue();

        public static Visibility Protected { get; } = new ProtectedValue();

        public static Visibility ProtectedInternal { get; } = new ProtectedInternalValue();

        public static Visibility PrivateProtected { get; } = new PrivateProtectedValue();

        public static Visibility Private { get; } = new PrivateValue();

        sealed record PublicValue : Visibility {
            public override string ToString() => nameof(Public);
        }

        sealed record InternalValue : Visibility {
            public override string ToString() => nameof(Internal);
        }

        sealed record ProtectedValue : Visibility {
            public override string ToString() => nameof(Protected);
        }

        sealed record ProtectedInternalValue : Visibility {
            public override string ToString() => nameof(ProtectedInternal);
        }

        sealed record PrivateProtectedValue : Visibility {
            public override string ToString() => nameof(PrivateProtected);
        }

        sealed record PrivateValue : Visibility {
            public override string ToString() => nameof(Private);
        }
    }
}
