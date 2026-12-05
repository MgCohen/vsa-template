namespace Umpire.Architecture;

public readonly struct Boundary : IEquatable<Boundary> {
    readonly bool closed;

    Boundary(bool closed) {
        this.closed = closed;
    }

    public static Boundary Open => new(false);
    public static Boundary Closed => new(true);

    public static bool operator ==(Boundary left, Boundary right) => left.Equals(right);

    public static bool operator !=(Boundary left, Boundary right) => !left.Equals(right);

    public static UseTags operator &(Boundary left, UseTags right) => UseTags.Of(left) & right;

    public bool Equals(Boundary other) => closed == other.closed;

    public override bool Equals(object? obj) => obj is Boundary other && Equals(other);

    public override int GetHashCode() => closed ? 1 : 0;

    public override string ToString() => closed ? "Closed" : "Open";
}
