namespace Facts.Infrastructure.Json;

using System.Text.Json;
using System.Text.Json.Serialization;
using Umpire.Architecture;
using Umpire.CheckModel;
using Trait = Umpire.CheckModel.Trait;

public sealed class TraitConverter(TagTypes tags) : JsonConverter<Trait> {
    const string AllOfKey = "allOf";
    const string AnyOfKey = "anyOf";
    const string NotKey = "not";

    public override Trait Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
        if (reader.TokenType == JsonTokenType.String) {
            return Leaf(reader.GetString()!);
        }
        if (reader.TokenType != JsonTokenType.StartObject) {
            throw new JsonException("A trait is a tag name, or an object with one key: allOf, anyOf or not.");
        }
        reader.Read();
        var key = reader.TokenType == JsonTokenType.PropertyName ? reader.GetString() : null;
        if (key is not (AllOfKey or AnyOfKey or NotKey)) {
            throw new JsonException($"The trait key {key ?? "(none)"} is not allOf, anyOf or not.");
        }
        reader.Read();
        var of = JsonSerializer.Deserialize<List<Trait>>(ref reader, options)
            ?? throw new JsonException($"The trait key {key} has no list.");
        reader.Read();
        if (reader.TokenType != JsonTokenType.EndObject) {
            throw new JsonException("A trait object has only one key.");
        }
        return key switch {
            AllOfKey when of.Count > 1 => new AllOfTrait(of),
            AnyOfKey when of.Count > 1 => new AnyOfTrait(of),
            NotKey when of.Count == 1 => new NotTrait(of[0]),
            AllOfKey or AnyOfKey => throw new JsonException($"The trait key {key} needs two or more traits."),
            _ => throw new JsonException($"The trait key {key} needs one trait."),
        };
    }

    public override void Write(Utf8JsonWriter writer, Trait value, JsonSerializerOptions options) {
        if (value is TagTrait leaf) {
            writer.WriteStringValue(leaf.Value is { } tag ? tags.Name(tag) : tags.NameOf(leaf.Type));
            return;
        }
        var (key, of) = value switch {
            AllOfTrait all => (AllOfKey, all.Of),
            AnyOfTrait any => (AnyOfKey, any.Of),
            NotTrait not => (NotKey, [not.Of]),
            _ => throw new JsonException($"The trait {value.GetType().Name} has no file form."),
        };
        writer.WriteStartObject();
        writer.WritePropertyName(key);
        writer.WriteStartArray();
        foreach (var trait in of) {
            Write(writer, trait, options);
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    TagTrait Leaf(string name) {
        var type = tags.TypeOf(name);
        if (type is null || !typeof(TypeTag).IsAssignableFrom(type)) {
            throw new JsonException($"The trait {name} is not the name of a type tag.");
        }
        return new TagTrait(tags.ValueOf(name)?.GetType() ?? type, tags.ValueOf(name));
    }
}
