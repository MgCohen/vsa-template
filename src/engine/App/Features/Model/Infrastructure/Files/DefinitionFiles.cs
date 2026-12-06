namespace Umpire.CheckModel;

using System.Text.Json;
using System.Text.Json.Nodes;
using Facts.Infrastructure.Json;
using Umpire.Config;

public static class DefinitionFiles {
    const string DataKey = "data";
    const string VersionKey = "version";

    public static JsonFileRepository<DefinitionEntry, string> In(JsonFiles files, StateLayout layout) =>
        files.In<DefinitionEntry, string>(layout.Definitions, layout.Paths.Definitions, name => name);

    public static string Text(JsonFiles files, DefinitionData data) => files.Write(DefinitionEntry.Of(data));

    public static string Text(JsonFiles files, string id, DefinitionData data) =>
        files.Write(new DefinitionEntry(id, data));

    public static DefinitionEntry Read(JsonFiles files, string text) {
        DefinitionEntry? entry;
        try {
            entry = files.Read<DefinitionEntry>(text);
        } catch (JsonException e) {
            throw new FormatException(e.Message, e);
        }
        return entry is { Id: not null, Data: not null }
            ? new DefinitionEntry(entry.Id, DefinitionData.Checked(entry.Data))
            : throw new FormatException("The text has no definition id or no data.");
    }

    public static bool IsCurrent(string text) {
        try {
            return JsonNode.Parse(text)?[DataKey]?[VersionKey] is JsonValue version
                && version.TryGetValue<int>(out var number) && number == DefinitionData.CurrentVersion;
        } catch (JsonException e) {
            throw new FormatException(e.Message, e);
        } catch (InvalidOperationException) {
            return false;
        }
    }
}
