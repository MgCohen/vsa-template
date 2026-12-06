namespace Umpire.Architecture;

public abstract record Access : PartOption {
    public static Access Internal { get; } = new InternalValue();

    public static Access Public { get; } = new PublicValue();

    internal abstract int Rank { get; }

    public bool IsWithin(Access limit) => Rank <= limit.Rank;

    public Access Narrowest(Access other) => Rank <= other.Rank ? this : other;

    sealed record InternalValue : Access {
        internal override int Rank => 0;

        public override string ToString() => nameof(Internal);
    }

    sealed record PublicValue : Access {
        internal override int Rank => 1;

        public override string ToString() => nameof(Public);
    }
}
