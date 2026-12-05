namespace Umpire.Architecture;

public sealed record TagError(TagErrorKind Kind, Type Key, IReadOnlyList<ITag> Tags) {
    public override string ToString() {
        var word = Kind == TagErrorKind.Duplicate ? "duplicate" : "not allowed";
        return $"{word}: {Key.Name} ({string.Join(", ", Tags)})";
    }
}
