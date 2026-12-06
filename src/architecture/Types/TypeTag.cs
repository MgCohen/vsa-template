namespace Umpire.Architecture;

using System.Collections.Generic;

public abstract record TypeTag : Tag<TypeTag> {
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

        sealed record ClassValue : Kind;

        sealed record StructValue : Kind;

        sealed record InterfaceValue : Kind;

        sealed record EnumValue : Kind;

        sealed record DelegateValue : Kind;
    }

    public abstract record Visibility : TypeTag {
        public static Visibility Public { get; } = new PublicValue();

        public static Visibility Internal { get; } = new InternalValue();

        public static Visibility Protected { get; } = new ProtectedValue();

        public static Visibility ProtectedInternal { get; } = new ProtectedInternalValue();

        public static Visibility PrivateProtected { get; } = new PrivateProtectedValue();

        public static Visibility Private { get; } = new PrivateValue();

        sealed record PublicValue : Visibility;

        sealed record InternalValue : Visibility;

        sealed record ProtectedValue : Visibility;

        sealed record ProtectedInternalValue : Visibility;

        sealed record PrivateProtectedValue : Visibility;

        sealed record PrivateValue : Visibility;
    }
}
