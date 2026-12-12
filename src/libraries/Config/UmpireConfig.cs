namespace Umpire.Config;

using System.Collections.Concurrent;
using System.Globalization;

public sealed class UmpireConfig {
    public const string FileName = ".umpireconfig";
    const char Separator = '.';
    static readonly char[] listSeparators = [',', ';'];

    static readonly ConcurrentDictionary<string, Read> reads = new(
        Path.DirectorySeparatorChar == '\\' ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    readonly ConfigTable root;

    UmpireConfig(ConfigTable root, string? filePath) {
        this.root = root;
        FilePath = filePath;
    }

    public static UmpireConfig Empty { get; } = new(new ConfigTable(), null);

    public string? FilePath { get; }

    public static UmpireConfig Parse(string toml) => Parse(toml, null);

    public static UmpireConfig In(string? folder) {
        if (string.IsNullOrWhiteSpace(folder)) {
            return Empty;
        }
        return Load(Path.GetFullPath(Path.Combine(folder, FileName))) ?? Empty;
    }

    public static UmpireConfig Find(string folder) {
        for (var current = new DirectoryInfo(Path.GetFullPath(folder)); current is not null; current = current.Parent) {
            var file = Path.Combine(current.FullName, FileName);
            if (Load(file) is { } config) {
                return config;
            }
        }
        return Empty;
    }

    public static IReadOnlyList<string> List(string? text) =>
        text is null ? [] : [.. text.Split(listSeparators).Select(item => item.Trim()).Where(item => item.Length > 0)];

    public string? Value(string path) => Text(Node(path));

    public IEnumerable<KeyValuePair<string, string>> Values() => Leaves(root, "");

    public IEnumerable<KeyValuePair<string, string>> Values(string table) =>
        Node(table) is ConfigTable found ? Leaves(found, table + Separator) : [];

    public IEnumerable<KeyValuePair<string, IReadOnlyList<string>?>> Lists(string table) =>
        Node(table) is ConfigTable found
            ? found.Entries.Select(pair => new KeyValuePair<string, IReadOnlyList<string>?>(
                pair.Key, pair.Value is List<object> items ? items.Select(Text).OfType<string>().ToList() : null))
            : [];

    internal ConfigTable? Table(string name) => Node(name) as ConfigTable;

    public OptionsTable Options<T>() where T : IUmpireOptions, new() {
        var name = new T().Key.Table;
        return new OptionsTable(Table(name), name, FilePath, typeof(T).Name);
    }

    static UmpireConfig Parse(string toml, string? file) => new(TomlReader.Read(toml, file ?? ""), file);

    static UmpireConfig? Load(string file) {
        if (!File.Exists(file)) {
            reads.TryRemove(file, out _);
            return null;
        }
        var written = File.GetLastWriteTimeUtc(file).Ticks;
        if (reads.TryGetValue(file, out var known) && known.Written == written) {
            return known.Config;
        }
        var config = Parse(File.ReadAllText(file), file);
        reads[file] = new Read(written, config);
        return config;
    }

    static IEnumerable<KeyValuePair<string, string>> Leaves(ConfigTable table, string prefix) {
        foreach (var pair in table.Entries) {
            var key = prefix + pair.Key;
            if (pair.Value is ConfigTable inner) {
                foreach (var leaf in Leaves(inner, key + Separator)) {
                    yield return leaf;
                }
            } else if (Text(pair.Value) is { } text) {
                yield return new(key, text);
            }
        }
    }

    static string? Text(object? value) => value switch {
        string text => text,
        bool flag => flag ? "true" : "false",
        long number => number.ToString(CultureInfo.InvariantCulture),
        ConfigFloat number => ConfigFloat.Format(number.Value),
        _ => null,
    };

    object? Node(string path) {
        object? current = root;
        foreach (var key in path.Split(Separator)) {
            current = current is ConfigTable table ? table.Find(key) : null;
        }
        return current;
    }

    sealed record Read(long Written, UmpireConfig Config);
}
