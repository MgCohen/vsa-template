namespace Facts.Infrastructure.Json;

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Umpire.CheckModel;

public sealed class DataNodeConverter : JsonConverterFactory {
    const string TypeKey = "type";
    const string WordsField = "Words";

    readonly IReadOnlyList<NodeForm> forms =
        [.. typeof(IDataNode).Assembly.GetTypes().Select(FormOf).OfType<NodeForm>()];

    public override bool CanConvert(Type typeToConvert) => typeof(IDataNode).IsAssignableFrom(typeToConvert);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(typeToConvert), forms)!;

    static NodeForm? FormOf(Type type) =>
        !type.IsAbstract && typeof(IDataNode).IsAssignableFrom(type) && WordsOf(type) is { } words
            ? new NodeForm(type, words)
            : null;

    static IReadOnlyList<string>? WordsOf(Type type) =>
        type.GetField(WordsField, BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as IReadOnlyList<string>;

    sealed record NodeForm(Type Type, IReadOnlyList<string> Words);

    sealed class Converter<T>(IReadOnlyList<NodeForm> forms) : JsonConverter<T> where T : IDataNode {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
            if (reader.TokenType == JsonTokenType.String) {
                return Make(reader.GetString()!, null, options);
            }
            if (reader.TokenType != JsonTokenType.StartObject) {
                throw new JsonException($"A {typeof(T).Name} is a word or an object.");
            }
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            return root.TryGetProperty(TypeKey, out var type) && type.ValueKind == JsonValueKind.String
                ? Make(type.GetString()!, root, options)
                : throw new JsonException($"A {typeof(T).Name} has no {TypeKey}.");
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) {
            var fields = RecordShape.Of(value.GetType()).Written(value).Where(field => field.Key != TypeKey).ToList();
            if (fields.Count == 0) {
                writer.WriteStringValue(value.Type);
                return;
            }
            writer.WriteStartObject();
            writer.WriteString(TypeKey, value.Type);
            foreach (var field in fields) {
                writer.WritePropertyName(field.Key);
                JsonSerializer.Serialize(writer, field.Property.GetValue(value), field.Property.PropertyType, options);
            }
            writer.WriteEndObject();
        }

        static object? Value(string word, RecordField field, JsonElement? data, JsonSerializerOptions options) {
            if (data is { } fields && fields.TryGetProperty(field.Key, out var value)
                && value.ValueKind != JsonValueKind.Null) {
                return value.Deserialize(field.Property.PropertyType, options);
            }
            return field.Missing
                ?? (field.IsOptional ? null : throw new JsonException($"{word} has no field {field.Key}."));
        }

        T Make(string word, JsonElement? data, JsonSerializerOptions options) {
            var form = forms.FirstOrDefault(f => typeof(T).IsAssignableFrom(f.Type) && f.Words.Contains(word))
                ?? throw new JsonException($"{word} is not a {typeof(T).Name}.");
            var shape = RecordShape.Of(form.Type);
            if (data?.EnumerateObject().Select(p => p.Name).FirstOrDefault(name => !shape.Has(name)) is { } unknown) {
                throw new JsonException($"{word} has the field {unknown}, but {form.Type.Name} does not have it.");
            }
            return (T)shape.Make(field => field.Key == TypeKey ? word : Value(word, field, data, options));
        }
    }
}
