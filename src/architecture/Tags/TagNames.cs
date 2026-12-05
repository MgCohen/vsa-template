namespace Umpire.Architecture;

using System.Text;

internal static class TagNames {
    public static string Of(string name) {
        var plain = name.Split('`')[0];
        var text = new StringBuilder();
        for (var i = 0; i < plain.Length; i++) {
            var c = plain[i];
            if (i > 0 && char.IsUpper(c) && (!char.IsUpper(plain[i - 1]) || NextIsLower(plain, i))) {
                text.Append('-');
            }
            text.Append(char.ToLowerInvariant(c));
        }
        return text.ToString();
    }

    static bool NextIsLower(string name, int i) => i + 1 < name.Length && char.IsLower(name[i + 1]);
}
