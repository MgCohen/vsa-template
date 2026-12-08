namespace Facts.Infrastructure.Json;

using System.Text.Json;
using System.Text.Json.Serialization;
using Umpire.Architecture;
using Umpire.CheckModel;

public sealed class DefinitionDataConverter(TagTypes tags) : JsonConverter<DefinitionData> {
    public override DefinitionData Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
        var stored = JsonSerializer.Deserialize<StoredDefinition>(ref reader, options)
            ?? throw new JsonException("The definition data is null.");
        try {
            return DefinitionForm.Data(stored, tags);
        } catch (FormatException e) {
            throw new JsonException(e.Message, e);
        }
    }

    public override void Write(Utf8JsonWriter writer, DefinitionData value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, DefinitionForm.Stored(value, tags), options);
}
