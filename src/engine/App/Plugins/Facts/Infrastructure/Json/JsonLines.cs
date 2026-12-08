namespace Facts.Infrastructure.Json;

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

public sealed class JsonLines(int width, IReadOnlyCollection<string> rowLists) {
    const int Step = 2;
    const char LineFeed = '\n';

    static readonly JsonSerializerOptions ScalarOptions =
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public int Width { get; } = width;

    public string Write(JsonNode? node) {
        var text = new StringBuilder();
        Value(text, node, 0, rows: false, key: null);
        return text.Append(LineFeed).ToString();
    }

    public static string Compact(JsonNode? node) => node switch {
        JsonObject value => "{" + string.Join(", ", value.Select(p => Scalar(p.Key) + ": " + Compact(p.Value))) + "}",
        JsonArray list => "[" + string.Join(", ", list.Select(Compact)) + "]",
        _ => node?.ToJsonString(ScalarOptions) ?? "null",
    };

    void Value(StringBuilder text, JsonNode? node, int indent, bool rows, string? key) {
        var start = indent + (key is null ? 0 : Scalar(key).Length + 2);
        switch (node) {
            case JsonObject value when !rows && !(key is not null && IsFlat(value) && Fits(start, value)):
                Block(text, '{', '}', [.. value.Select(p => new Item(p.Key, p.Value))], indent, rows: false);
                break;
            case JsonArray list when !rows && list.Count > 0 && (IsRowList(key) || !IsShort(start, list)):
                Block(text, '[', ']', [.. list.Select(item => new Item(null, item))], indent, IsRowList(key));
                break;
            default:
                text.Append(Compact(node));
                break;
        }
    }

    void Block(StringBuilder text, char open, char close, IReadOnlyList<Item> items, int indent, bool rows) {
        text.Append(open);
        if (items.Count == 0) {
            text.Append(close);
            return;
        }
        var inner = indent + Step;
        for (var i = 0; i < items.Count; i++) {
            text.Append(LineFeed).Append(' ', inner);
            if (items[i].Key is { } key) {
                text.Append(Scalar(key)).Append(": ");
            }
            Value(text, items[i].Node, inner, rows, items[i].Key);
            if (i + 1 < items.Count) {
                text.Append(',');
            }
        }
        text.Append(LineFeed).Append(' ', indent).Append(close);
    }

    bool IsRowList(string? key) => key is not null && rowLists.Contains(key);

    bool Fits(int start, JsonNode node) => start + Compact(node).Length <= Width;

    bool IsShort(int start, JsonArray list) => IsFlat(list) && Fits(start, list);

    static bool IsFlat(JsonObject value) => value.All(p => p.Value is not JsonObject and not JsonArray);

    static bool IsFlat(JsonArray list) => list.All(item => item is not JsonObject and not JsonArray);

    static string Scalar(string text) => JsonValue.Create(text)!.ToJsonString(ScalarOptions);

    sealed record Item(string? Key, JsonNode? Node);
}
