namespace Umpire.Serialization;

using System.Text.Json.Nodes;

sealed class JsonFormat : IFormat {
    public JsonNode Read(object? content) => content switch {
        null => new JsonObject(),
        JsonNode node => node,
        string text => JsonNode.Parse(text) ?? new JsonObject(),
        _ => throw new ArgumentException($"JSON content is text or a JsonNode, not {content.GetType().Name}."),
    };

    public object Write(JsonNode? node) => node?.ToJsonString(SerializerJson.Options) ?? "null";
}
