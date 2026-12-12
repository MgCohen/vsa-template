namespace Umpire.Serialization;

using System.Text.Json;
using System.Text.Json.Nodes;

interface IFormat {
    JsonSerializerOptions ReadOptions { get; }

    JsonSerializerOptions WriteOptions { get; }

    JsonNode Read(object? content);

    object Write(JsonNode? node);
}
