namespace Umpire.CheckModel;

public sealed class DataNames {
    const char Dot = '.';
    const char Nested = '+';
    const char At = '@';

    readonly IReadOnlyList<string> names;
    readonly Dictionary<string, int> indexes = new(StringComparer.Ordinal);

    public DataNames(IReadOnlyList<DataType> types, Func<string, bool> isWord) {
        var full = types.Select(type => type.Name.Replace(Nested, Dot)).ToList();
        names = [.. types.Select((type, i) => ShortName(full, i, isWord) ?? type.Name + At + type.Assembly)];
        for (var i = 0; i < names.Count; i++) {
            if (!indexes.ContainsKey(names[i])) {
                indexes[names[i]] = i;
            }
        }
    }

    public string Of(int index) => names[index];

    public bool Has(string name) => indexes.ContainsKey(name);

    public int IndexOf(string name) => indexes.TryGetValue(name, out var index)
        ? index
        : throw new FormatException($"The definition has no type with the name {name}.");

    static string? ShortName(List<string> full, int index, Func<string, bool> isWord) {
        var parts = full[index].Split(Dot);
        for (var n = 1; n <= parts.Length; n++) {
            var name = string.Join(Dot.ToString(), parts.Skip(parts.Length - n));
            if (!isWord(name) && full.Count(other => Ends(other, name)) == 1) {
                return name;
            }
        }
        return null;
    }

    static bool Ends(string full, string name) => full == name || full.EndsWith(Dot + name, StringComparison.Ordinal);
}
