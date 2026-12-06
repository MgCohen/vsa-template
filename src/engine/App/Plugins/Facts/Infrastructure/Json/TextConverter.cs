namespace Facts.Infrastructure.Json;

using System.Text.Json;
using System.Text.Json.Serialization;

public abstract class TextConverter<T> : JsonConverter<T> {
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && reader.GetString() is { } text
            ? Parse(text)
            : throw new JsonException($"A {typeof(T).Name} value must be a JSON string.");

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        writer.WriteStringValue(Format(value));

    protected abstract T Parse(string text);

    protected abstract string Format(T value);
}
