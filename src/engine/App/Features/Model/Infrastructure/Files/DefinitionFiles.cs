namespace Umpire.CheckModel;

using System.Text.Json.Nodes;
using Facts.Infrastructure.Json;
using Umpire.Config;
using Umpire.Vsa.Infrastructure;

internal static class DefinitionFiles {
    const string DataKey = "data";
    const int LineWidth = 100;

    public static JsonLines Lines { get; } = new(LineWidth, []);

    public static JsonFileRepository<DefinitionEntry, string> In(JsonFiles files, StateLayout layout) =>
        files.In<DefinitionEntry, string>(layout.Definitions, StateLayout.DefinitionExtension, name => name, Lines);

    public static DefinitionEntry Read(JsonFiles files, string text) => Read(files, JsonFiles.Parse(text));

    public static DefinitionEntry Read(JsonFiles files, JsonNode node) {
        var version = VersionOf(node);
        if (version != DefinitionData.CurrentVersion) {
            throw new FormatException(DefinitionData.VersionText(version));
        }
        var entry = files.Read<DefinitionEntry>(node);
        return new DefinitionEntry(entry.Id, DefinitionData.Checked(entry.Data));
    }

    public static bool IsCurrent(JsonNode node) => VersionOf(node) == DefinitionData.CurrentVersion;

    public static int VersionOf(JsonNode node) {
        try {
            return JsonFiles.VersionOf((node as JsonObject)?[DataKey]);
        } catch (ArgumentException e) {
            throw new FormatException(e.Message, e);
        }
    }
}
