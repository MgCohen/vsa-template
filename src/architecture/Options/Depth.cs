namespace Umpire.Architecture;

public abstract record Depth : PartOption {
    public static Depth Self { get; } = new SelfValue();

    public static Depth WithChildren { get; } = new WithChildrenValue();

    sealed record SelfValue : Depth {
        public override string ToString() => nameof(Self);
    }

    sealed record WithChildrenValue : Depth {
        public override string ToString() => nameof(WithChildren);
    }
}
