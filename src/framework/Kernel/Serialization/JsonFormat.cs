namespace Umpire.Serialization;

using System.Text.Json.Nodes;

sealed class JsonFormat : IFormat {
    const string CarriageReturn = "\r\n";
    const string LineFeed = "\n";

    public JsonNode Read(object? content) => content switch {
        null => new JsonObject(),
        JsonNode node => node,
        string text => JsonNode.Parse(text) ?? new JsonObject(),
        _ => throw new ArgumentException($"JSON content is text or a JsonNode, not {content.GetType().Name}."),
    };

    public object Write(JsonNode? node) =>
        (node?.ToJsonString(SerializerJson.WriteOptions) ?? "null").Replace(CarriageReturn, LineFeed) + LineFeed;
}
