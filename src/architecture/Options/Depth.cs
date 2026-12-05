namespace Umpire.Architecture;

public readonly struct Depth : IEquatable<Depth> {
    readonly bool withChildren;

    Depth(bool withChildren) {
        this.withChildren = withChildren;
    }

    public static Depth Self => new(false);
    public static Depth WithChildren => new(true);

    public static bool operator ==(Depth left, Depth right) => left.Equals(right);

    public static bool operator !=(Depth left, Depth right) => !left.Equals(right);

    public static UseTags operator &(Depth left, UseTags right) => UseTags.Of(left) & right;

    public bool Equals(Depth other) => withChildren == other.withChildren;

    public override bool Equals(object? obj) => obj is Depth other && Equals(other);

    public override int GetHashCode() => withChildren ? 1 : 0;

    public override string ToString() => withChildren ? "WithChildren" : "Self";
}
