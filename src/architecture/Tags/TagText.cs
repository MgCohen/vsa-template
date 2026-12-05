namespace Umpire.Architecture;

using System.Globalization;
using System.Text;

internal static class TagText {
    public static IReadOnlyList<Token> Split(string text) {
        var tokens = new List<Token>();
        var part = new StringBuilder();
        var quoted = false;
        var inQuote = false;
        for (var i = 0; i < text.Length; i++) {
            var c = text[i];
            if (inQuote && c == '\\' && i + 1 < text.Length && text[i + 1] is '\'' or '\\') {
                part.Append(text[i + 1]);
                i++;
            } else if (c == '\'') {
                inQuote = !inQuote;
                quoted = true;
            } else if (c == ':' && !inQuote) {
                tokens.Add(new Token(part.ToString(), quoted));
                part.Clear();
                quoted = false;
            } else {
                part.Append(c);
            }
        }
        if (inQuote) {
            throw new FormatException("a quote is not closed");
        }
        tokens.Add(new Token(part.ToString(), quoted));
        return tokens;
    }

    public static string Write(object? value) => value switch {
        string text => $"'{text.Replace("\\", "\\\\").Replace("'", "\\'")}'",
        bool flag => flag ? "true" : "false",
        int number => number.ToString(CultureInfo.InvariantCulture),
        null => throw new FormatException("a null value has no file form"),
        _ => throw new FormatException($"a value of type {value.GetType().Name} has no file form"),
    };

    public static object Read(Token token, Type type) {
        if (type == typeof(string)) {
            return token.IsQuoted ? token.Text : throw new FormatException($"the text {token.Text} has no quotes");
        }
        if (token.IsQuoted) {
            throw new FormatException($"the value '{token.Text}' is not a {type.Name}");
        }
        if (type == typeof(bool) && bool.TryParse(token.Text, out var flag)) {
            return flag;
        }
        var culture = CultureInfo.InvariantCulture;
        if (type == typeof(int) && int.TryParse(token.Text, NumberStyles.Integer, culture, out var n)) {
            return n;
        }
        throw new FormatException($"the value {token.Text} is not a {type.Name}");
    }

    public static bool HasForm(Type type) => type == typeof(string) || type == typeof(bool) || type == typeof(int);

    public sealed record Token(string Text, bool IsQuoted);
}
