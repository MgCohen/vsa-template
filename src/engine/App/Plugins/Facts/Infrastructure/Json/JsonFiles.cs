namespace Facts.Infrastructure.Json;

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Umpire.Architecture;
using Umpire.Kernels;
using Umpire.Serialization;
using Umpire.Vsa.Domain;
using Umpire.Vsa.Infrastructure;

public sealed class JsonFiles {
    const string VersionKey = "version";
    const string NullableName = "System.Runtime.CompilerServices.NullableAttribute";
    const string NullableContextName = "System.Runtime.CompilerServices.NullableContextAttribute";
    const byte NotNull = 1;

    static readonly Lazy<JsonFiles> shared = new(() => new JsonFiles(ConvertersOf(TagTypes.Scan(TagAssemblies))));

    readonly JsonSerializerOptions options;
    readonly Serializer serializer;

    public JsonFiles(IEnumerable<JsonConverter> converters) {
        options = new JsonSerializerOptions(SerializerJson.WriteOptions) {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { OnlyRecordFields } },
        };
        foreach (var converter in converters) {
            options.Converters.Add(converter);
        }
        serializer = new Serializer(new AppTypes(), [new NodeConverter()], [new JsonFormat(options, options)]);
        options.Converters.Add(new ConverterBridge(serializer));
    }

    public static JsonFiles Default => shared.Value;

    public static IReadOnlyList<Assembly> TagAssemblies => [typeof(ITag).Assembly, typeof(JsonFiles).Assembly];

    public static IReadOnlyList<JsonConverter> ConvertersOf(TagTypes tags) =>
        [
            new TypeRefConverter(), new AccessConverter(), new TagConverter(tags), new TagSetConverter(tags),
            new TraitConverter(tags), new DefinitionDataConverter(tags),
        ];

    public static JsonNode Parse(string text) {
        try {
            return JsonNode.Parse(text) ?? throw new FormatException("The file is empty.");
        } catch (Exception e) when (e is JsonException or ArgumentException) {
            throw new FormatException(e.Message, e);
        }
    }

    public static int VersionOf(JsonNode? node) {
        try {
            return (node as JsonObject)?[VersionKey] is JsonValue value && value.TryGetValue<int>(out var version) ? version : 0;
        } catch (ArgumentException e) {
            throw new FormatException(e.Message, e);
        }
    }

    public JsonFileRepository<T, TId> In<T, TId>(
        string folder, string extension, Func<TId, string> nameOf, JsonLines? lines = null)
        where T : Entity<TId>
        where TId : notnull => new(folder, extension, nameOf, value => Write(value, lines), ReadOrNull<T>);

    public string Write<T>(T value) => serializer.ToJson(value);

    public string Write<T>(T value, JsonLines? lines) =>
        lines is null ? Write(value) : lines.Write(JsonNode.Parse(Write(value)));

    public T? Read<T>(string text) {
        var read = serializer.FromJson<T>(text);
        return read.Error is { } error ? throw new JsonException(error.Message) : read.Value;
    }

    T? ReadOrNull<T>(string text) where T : class {
        try {
            return Read<T>(text);
        } catch (JsonException) {
            return null;
        }
    }

    public T Read<T>(JsonNode node) {
        var read = serializer.FromJson<T>(node);
        return read.Error is { } error ? throw new FormatException(error.Message) : read.Value;
    }

    internal static ConstructorInfo? WidestConstructorOf(Type type) =>
        type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault();

    static void OnlyRecordFields(JsonTypeInfo info) {
        if (info.Kind != JsonTypeInfoKind.Object || WidestConstructorOf(info.Type) is not { } constructor) {
            return;
        }
        var parameters = constructor.GetParameters().ToDictionary(p => p.Name!, StringComparer.OrdinalIgnoreCase);
        var notNull = new List<JsonPropertyInfo>();
        foreach (var property in info.Properties.ToList()) {
            if (!parameters.TryGetValue(property.Name, out var parameter)) {
                info.Properties.Remove(property);
                continue;
            }
            property.IsRequired = property.Set is not null && !parameter.HasDefaultValue && !IsNullable(parameter);
            if (!parameter.HasDefaultValue && !IsNullable(parameter) && !parameter.ParameterType.IsValueType) {
                notNull.Add(property);
            }
        }
        if (notNull.Count > 0) {
            info.OnDeserialized = value => {
                if (notNull.FirstOrDefault(property => property.Get!(value) is null) is { } missing) {
                    throw new JsonException($"The {info.Type.Name} has no \"{missing.Name}\".");
                }
            };
        }
    }

    static bool IsNullable(ParameterInfo parameter) {
        if (parameter.ParameterType.IsValueType) {
            return Nullable.GetUnderlyingType(parameter.ParameterType) is not null;
        }
        var flag = FlagOf(parameter.CustomAttributes, NullableName)
            ?? FlagOf(parameter.Member.CustomAttributes, NullableContextName)
            ?? ContextOf(parameter.Member.DeclaringType);
        return flag != NotNull;
    }

    static byte? ContextOf(Type? type) =>
        type is null ? null : FlagOf(type.CustomAttributes, NullableContextName) ?? ContextOf(type.DeclaringType);

    static byte? FlagOf(IEnumerable<CustomAttributeData> attributes, string name) =>
        attributes.FirstOrDefault(a => a.AttributeType.FullName == name) is { } attribute
            ? attribute.ConstructorArguments[0].Value switch {
                byte flag => flag,
                IReadOnlyCollection<CustomAttributeTypedArgument> flags => flags.First().Value as byte?,
                _ => null,
            }
            : null;
}
