namespace Facts.Infrastructure.Json;

using System.Text.Json;
using System.Text.Json.Serialization;
using Umpire.Architecture;

public sealed class TagSetConverter(TagTypes tags) : JsonConverterFactory {
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(IReadOnlyTagSet<>);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(
            typeof(Converter<>).MakeGenericType(typeToConvert.GetGenericArguments()[0]), tags)!;

    sealed class Converter<T>(TagTypes tags) : JsonConverter<IReadOnlyTagSet<T>> where T : ITag {
        public override IReadOnlyTagSet<T> Read(
            ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
            var texts = JsonSerializer.Deserialize<string[]>(ref reader, options)
                ?? throw new JsonException($"A set of {typeof(T).Name} is a list of tag texts.");
            var read = tags.Read<T>(texts);
            if (read.Errors.Count > 0) {
                throw new JsonException(string.Join("; ", read.Errors.Select(e => e.ToString())));
            }
            return read.Tags.ToReadOnly();
        }

        public override void Write(Utf8JsonWriter writer, IReadOnlyTagSet<T> value, JsonSerializerOptions options) {
            writer.WriteStartArray();
            foreach (var tag in value) {
                writer.WriteStringValue(tags.Name(tag));
            }
            writer.WriteEndArray();
        }
    }
}
