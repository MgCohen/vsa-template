namespace Umpire.Serialization;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using Umpire.Config;

sealed class TomlFormat(JsonSerializerOptions? readOptions = null) : IFormat {
    const string Source = "the TOML text";

    public static JsonSerializerOptions Options { get; } = new(SerializerJson.Options) {
        NumberHandling = SerializerJson.Options.NumberHandling | JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public static JsonSerializerOptions Sections { get; } = new(Options) {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public JsonSerializerOptions ReadOptions { get; } = readOptions ?? Options;

    public JsonSerializerOptions WriteOptions => SerializerJson.WriteOptions;

    public JsonNode Read(object? content) => Node(content switch {
        null => new ConfigTable(),
        string text => TomlReader.Read(text, Source),
        _ => content,
    })!;

    public object Write(JsonNode? node) => throw new NotSupportedException("The TOML format is read only.");

    static JsonNode? Node(object value) => value switch {
        ConfigTable table => new JsonObject(
            table.Entries.Select(pair => new KeyValuePair<string, JsonNode?>(pair.Key, Node(pair.Value)))),
        List<object> items => new JsonArray([.. items.Select(Node)]),
        string text => text,
        bool flag => flag,
        long number => number,
        ConfigFloat number => number.IsFinite
            ? JsonNode.Parse(number.Text.Replace("_", "").TrimStart('+'))
            : number.Value.ToString(CultureInfo.InvariantCulture),
        _ => throw new ArgumentException($"TOML content is text or a table, not {value.GetType().Name}."),
    };
}
