namespace Umpire.Architecture;

public sealed record TagReadError(TagReadErrorKind Kind, string Text, string? Reason = null) {
    public override string ToString() {
        var word = Kind switch {
            TagReadErrorKind.Unknown => "unknown",
            TagReadErrorKind.WrongFamily => "wrong family",
            _ => "bad data",
        };
        return Reason is null ? $"{word}: {Text}" : $"{word}: {Text} ({Reason})";
    }
}
