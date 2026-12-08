namespace Umpire.CheckModel;

using System.Text;

public static class MemberText {
    const char Dot = '.';
    const char Open = '(';
    const int NameParts = 2;

    public static string Short(string text) {
        var open = text.IndexOf(Open);
        return open < 0 ? Name(text) : Name(text.Substring(0, open)) + Types(text.Substring(open));
    }

    static string Name(string name) {
        var parts = TopParts(name);
        return parts.Count <= NameParts ? name : string.Join(Dot.ToString(), parts.Skip(parts.Count - NameParts));
    }

    static List<string> TopParts(string name) {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < name.Length; i++) {
            depth += name[i] switch { '<' => 1, '>' => -1, _ => 0 };
            if (name[i] == Dot && depth == 0) {
                parts.Add(name.Substring(start, i - start));
                start = i + 1;
            }
        }
        parts.Add(name.Substring(start));
        return parts;
    }

    static string Types(string text) {
        var result = new StringBuilder();
        var start = 0;
        for (var i = 0; i < text.Length; i++) {
            var c = text[i];
            if (c == Dot && i + 1 < text.Length && IsName(text[i + 1])) {
                result.Length = start;
                continue;
            }
            result.Append(c);
            if (!IsName(c)) {
                start = result.Length;
            }
        }
        return result.ToString();
    }

    static bool IsName(char c) => char.IsLetterOrDigit(c) || c is '_' or '`';
}
