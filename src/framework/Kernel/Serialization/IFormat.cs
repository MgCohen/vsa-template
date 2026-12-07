namespace Umpire.Serialization;

using System.Text.Json.Nodes;

interface IFormat {
    JsonNode Read(object? content);

    object Write(JsonNode? node);
}
