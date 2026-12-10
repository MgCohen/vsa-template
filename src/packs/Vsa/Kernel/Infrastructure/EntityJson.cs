namespace Umpire.Vsa.Infrastructure;

using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Umpire.Vsa.Domain;

static class EntityJson {
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static readonly JsonSerializerOptions options = new() {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { WithNonPublicMembers } },
    };

    public static string Write<T>(T entity) => JsonSerializer.Serialize(entity, options);

    public static T Read<T>(string text) where T : class {
        try {
            return JsonSerializer.Deserialize<T>(text, options) ?? throw new FormatException("the file holds no entity.");
        } catch (Exception e) when (e is JsonException or NotSupportedException) {
            throw new FormatException(e.Message, e);
        }
    }

    static void WithNonPublicMembers(JsonTypeInfo info) {
        if (info.Kind != JsonTypeInfoKind.Object) {
            return;
        }
        if (info.CreateObject is null && info.Type.GetConstructors().Length == 0
            && info.Type.GetConstructor(Instance, null, Type.EmptyTypes, null) is { } empty) {
            info.CreateObject = () => empty.Invoke(null);
        }
        foreach (var property in info.Properties) {
            if (property.AttributeProvider is not PropertyInfo member) {
                continue;
            }
            if (property.Set is null && member.GetSetMethod(true) is { } setter) {
                property.Set = (target, value) => setter.Invoke(target, [value]);
            }
            if (IsEntityId(member)) {
                property.IsRequired = true;
            }
        }
    }

    static bool IsEntityId(PropertyInfo member) =>
        member.DeclaringType is { IsGenericType: true } declaring
        && declaring.GetGenericTypeDefinition() == typeof(Entity<>)
        && member.Name == nameof(Entity<object>.Id);
}
