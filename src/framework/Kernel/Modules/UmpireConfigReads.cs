namespace Umpire.Config;

using Umpire.Kernels;
using Umpire.Serialization;

public static class UmpireConfigReads {
    internal static readonly Serializer Modules = new(new AppTypes(), [], [new TomlFormat()]);

    static readonly Serializer sections = new(new AppTypes(), [], [new TomlFormat(TomlFormat.Sections)]);

    public static T Get<T>(this UmpireConfig config) where T : class, IUmpireOptions, new() =>
        Table<T>(config, new T().Key.Table, sections) ?? new T();

    internal static T? Table<T>(UmpireConfig config, string name, Serializer serializer) where T : class {
        if (config.Table(name) is not { } table) {
            return null;
        }
        var read = serializer.FromToml<T>(table);
        return read.Error is { } error
            ? throw new InvalidOperationException(
                $"The table [{name}] of {config.FilePath ?? "the TOML text"} does not fit {typeof(T).Name}: "
                + error.Message)
            : read.Value;
    }
}
