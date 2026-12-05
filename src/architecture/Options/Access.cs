namespace Umpire.Architecture;

public readonly struct Access : IEquatable<Access> {
    readonly bool isInternal;

    Access(bool isInternal) {
        this.isInternal = isInternal;
    }

    public static Access Internal => new(true);
    public static Access Public => new(false);

    public static bool operator ==(Access left, Access right) => left.Equals(right);

    public static bool operator !=(Access left, Access right) => !left.Equals(right);

    public static UseTags operator &(Access left, UseTags right) => UseTags.Of(left) & right;

    public bool Equals(Access other) => isInternal == other.isInternal;

    public override bool Equals(object? obj) => obj is Access other && Equals(other);

    public override int GetHashCode() => isInternal ? 1 : 0;

    public override string ToString() => isInternal ? "Internal" : "Public";
}

public static class AccessOrder {
    public static bool IsWithin(this Access access, Access limit) =>
        access == Access.Internal || limit == Access.Public;

    public static Access Narrowest(this Access first, Access second) => first == Access.Internal ? first : second;
}
