namespace Facts.Infrastructure.Json;

using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Umpire.Architecture;
using Umpire.Vsa.Domain;

public sealed class JsonFiles {
    const string CarriageReturn = "\r\n";
    const string LineFeed = "\n";

    static readonly Lazy<JsonFiles> shared = new(() => {
        var tags = TagTypes.Scan([typeof(ITag).Assembly, typeof(JsonFiles).Assembly]);
        return new JsonFiles([
            new TypeRefConverter(), new TagConverter(tags), new TagSetConverter(tags), new RecordTagConverter(),
        ]);
    });

    readonly JsonSerializerOptions options;

    public JsonFiles(IEnumerable<JsonConverter> converters) {
        options = new JsonSerializerOptions {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { OnlyRecordFields } },
        };
        foreach (var converter in converters) {
            options.Converters.Add(converter);
        }
        options.Converters.Add(new JsonStringEnumConverter());
    }

    public static JsonFiles Default => shared.Value;

    public JsonFileRepository<T, TId> In<T, TId>(string folder, string pattern, Func<TId, string> valueOf)
        where T : Entity<TId>
        where TId : notnull => new(folder, pattern, valueOf, this);

    public string Write<T>(T value) =>
        JsonSerializer.Serialize(value, options).Replace(CarriageReturn, LineFeed) + LineFeed;

    public T? Read<T>(string text) => JsonSerializer.Deserialize<T>(text, options);

    static void OnlyRecordFields(JsonTypeInfo info) {
        if (info.Kind != JsonTypeInfoKind.Object || WidestConstructorOf(info.Type) is not { } constructor) {
            return;
        }
        var parameters = constructor.GetParameters().ToDictionary(p => p.Name!, StringComparer.OrdinalIgnoreCase);
        foreach (var property in info.Properties.ToList()) {
            if (parameters.TryGetValue(property.Name, out var parameter)) {
                property.IsRequired = property.Set is not null && IsRequired(parameter);
            } else {
                info.Properties.Remove(property);
            }
        }
    }

    static ConstructorInfo? WidestConstructorOf(Type type) =>
        type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault();

    static bool IsRequired(ParameterInfo parameter) =>
        !parameter.HasDefaultValue && Nullable.GetUnderlyingType(parameter.ParameterType) is null;
}
