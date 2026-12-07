namespace Umpire.CheckModel;

using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Umpire.Files;

static class SourceSearch {
    const string Kind = @"\b(?:class|struct|interface|enum|record(?:\s+(?:class|struct))?)\s+";
    const string Delegate = @"\bdelegate\b[^\n;({]*?\b";
    const string Comment = "//";
    const string Using = "using ";
    const string Name = "name";

    static readonly ConcurrentDictionary<string, Text> Texts = new(StringComparer.OrdinalIgnoreCase);

    public static SourcePosition? Find(string file, string word, int fromLine, bool isDeclaration) {
        if (Lines(file) is not { } lines) {
            return null;
        }
        var name = $"(?<{Name}>{Regex.Escape(word)})\\b";
        var pattern = new Regex(isDeclaration ? $"{Kind}{name}|{Delegate}{name}(?=\\s*[<(])" : $"\\b{name}");
        for (var i = Math.Max(0, fromLine - 1); i < lines.Count; i++) {
            var line = lines[i].TrimStart();
            if (line.StartsWith(Comment, StringComparison.Ordinal) || !isDeclaration && line.StartsWith(Using, StringComparison.Ordinal)) {
                continue;
            }
            if (pattern.Match(lines[i]) is { Success: true } match) {
                return new SourcePosition(i + 1, match.Groups[Name].Index + 1);
            }
        }
        return null;
    }

    static IReadOnlyList<string>? Lines(string file) {
        try {
            var modified = File.GetLastWriteTimeUtc(file).Ticks;
            if (Texts.TryGetValue(file, out var known) && known.Modified == modified) {
                return known.Lines;
            }
            var lines = TextFile.ToLf(File.ReadAllText(file)).Split('\n');
            Texts[file] = new Text(modified, lines);
            return lines;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
            return null;
        }
    }

    sealed record Text(long Modified, IReadOnlyList<string> Lines);
}
