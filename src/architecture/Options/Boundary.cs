namespace Umpire.Architecture;

public abstract record Boundary : PartOption {
    public static Boundary Open { get; } = new OpenValue();

    public static Boundary Closed { get; } = new ClosedValue();

    sealed record OpenValue : Boundary {
        public override string ToString() => nameof(Open);
    }

    sealed record ClosedValue : Boundary {
        public override string ToString() => nameof(Closed);
    }
}
