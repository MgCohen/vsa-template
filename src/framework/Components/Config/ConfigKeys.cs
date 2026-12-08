namespace Umpire.Config;

public sealed class ConfigKeys(params ConfigKey[] rows) {
    public static ConfigKey Messages { get; } = new("umpire.messages");

    public static ConfigKeys Runtime { get; } = new(Messages);

    public IReadOnlyList<ConfigKey> Rows { get; } = rows;

    public bool Has(string table) => Rows.Any(row => string.Equals(row.Table, table, StringComparison.OrdinalIgnoreCase));
}
