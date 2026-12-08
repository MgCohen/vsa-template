namespace Umpire.Serialization;

using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

sealed class ConverterBridge(Serializer serializer, ConverterBridge? root = null, Type? except = null)
    : JsonConverterFactory {
    readonly ConcurrentDictionary<Type, JsonSerializerOptions> optionsOf = new();
    JsonSerializerOptions? outer;

    internal Serializer Serializer => serializer;

    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert != except && serializer.CustomOf(typeToConvert) is not null;

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) {
        if (root is null) {
            outer ??= options;
        }
        return (JsonConverter)Activator.CreateInstance(typeof(Field<>).MakeGenericType(typeToConvert), root ?? this)!;
    }

    JsonSerializerOptions OptionsFor(Type type) => optionsOf.GetOrAdd(type, _ => {
        var copy = new JsonSerializerOptions(outer!);
        copy.Converters.Remove(this);
        copy.Converters.Insert(0, new ConverterBridge(serializer, this, type));
        return copy;
    });

    sealed class Field<T>(ConverterBridge bridge) : JsonConverter<T> {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
            var converter = bridge.Serializer.CustomOf(typeToConvert)!;
            var context = new SerializerContext(typeToConvert, bridge.Serializer.Types, new JsonFormat()) {
                Content = JsonNode.Parse(ref reader),
            };
            var type = converter.TypeOf(context);
            var values = type.Error is null ? converter.ValuesOf(type.Value, context) : type.Error;
            if (values.Error is { } error) {
                throw new JsonException(error.Message);
            }
            return (T)values.Value.Deserialize(type.Value, bridge.OptionsFor(type.Value))!;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) {
            var converter = bridge.Serializer.CustomOf(value!.GetType())!;
            var node = converter.NodeOf(value, bridge.OptionsFor(value.GetType()));
            if (node is null) {
                writer.WriteNullValue();
            } else {
                node.WriteTo(writer, options);
            }
        }
    }
}
