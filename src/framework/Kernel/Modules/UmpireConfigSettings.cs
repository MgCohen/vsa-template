namespace Umpire.Kernels;

using Umpire.Config;
using Umpire.Serialization;

public sealed class UmpireConfigSettings(UmpireConfig config) : ISettingsProvider {
    readonly Serializer serializer = new(new AppTypes(), [], [new TomlFormat()]);

    public TSettings? Get<TSettings>(Module module) where TSettings : class, new() {
        if (config.Table(module.Name) is not { } table) {
            return null;
        }
        var read = serializer.FromToml<TSettings>(table);
        return read.Error is { } error
            ? throw new InvalidOperationException(
                $"The table [{module.Name}] of {config.FilePath ?? "the TOML text"} "
                + $"does not fit {typeof(TSettings).Name}: {error.Message}")
            : read.Value;
    }
}
