namespace Umpire.Config;

public sealed class OptionsTable {
    const string TomlText = "the TOML text";

    readonly ConfigTable? table;
    readonly string name;
    readonly string source;
    readonly string options;

    internal OptionsTable(ConfigTable? table, string name, string? file, string options) {
        this.table = table;
        this.name = name;
        source = file ?? TomlText;
        this.options = options;
    }

    public string? Text(string key) => Find(key) switch {
        null => null,
        string text => text,
        _ => throw NotValid(key),
    };

    public string Text(string key, string fallback) => Text(key) ?? fallback;

    public bool Flag(string key, bool fallback) => Find(key) switch {
        null => fallback,
        bool flag => flag,
        string text when bool.TryParse(text, out var flag) => flag,
        _ => throw NotValid(key),
    };

    object? Find(string key) => table?.Find(key);

    InvalidOperationException NotValid(string key) => new(
        $"The table [{name}] of {source} does not fit {options}: "
        + $"The value '{table?.Spelling(key) ?? key}' of {options} is not valid.");
}
