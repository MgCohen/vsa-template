namespace Umpire.Architecture;

public readonly struct UseTags : IEquatable<UseTags> {
    readonly IReadOnlyList<object>? items;

    UseTags(IReadOnlyList<object> items) {
        this.items = items;
    }

    internal IReadOnlyList<object> Items => items ?? [];
    internal IReadOnlyList<Access> Accesses => [.. Items.OfType<Access>()];
    internal IReadOnlyList<Depth> Depths => [.. Items.OfType<Depth>()];
    internal IReadOnlyList<Boundary> Boundaries => [.. Items.OfType<Boundary>()];
    internal Access? Access => Accesses.Count > 0 ? Accesses[Accesses.Count - 1] : null;
    internal Depth? Depth => Depths.Count > 0 ? Depths[Depths.Count - 1] : null;
    internal Boundary? Boundary => Boundaries.Count > 0 ? Boundaries[Boundaries.Count - 1] : null;
    internal bool HasOnlyDepth => Items.All(item => item is Depth);

    public static UseTags operator &(UseTags left, UseTags right) => new([.. left.Items, .. right.Items]);

    public static bool operator ==(UseTags left, UseTags right) => left.Equals(right);

    public static bool operator !=(UseTags left, UseTags right) => !left.Equals(right);

    public static implicit operator UseTags(Access? access) => Of(access);

    public static implicit operator UseTags(Depth? depth) => Of(depth);

    public static implicit operator UseTags(Boundary? boundary) => Of(boundary);

    public bool Equals(UseTags other) => Items.SequenceEqual(other.Items);

    public override bool Equals(object? obj) => obj is UseTags other && Equals(other);

    public override int GetHashCode() => Items.Aggregate(17, (hash, item) => (hash * 31) + item.GetHashCode());

    public override string ToString() =>
        string.Join(", ", Accesses.Cast<object>().Concat(Depths.Cast<object>()).Concat(Boundaries.Cast<object>()));

    internal static UseTags Of(object? tag) => tag is null ? default : new([tag]);
}
