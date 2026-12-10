namespace Umpire.Vsa.Infrastructure;

using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Umpire.Vsa.Domain;

static class EntityJson {
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags Declared = Instance | BindingFlags.DeclaredOnly;
    const string BackingStart = "<";
    const string BackingEnd = ">k__BackingField";

    static readonly ConcurrentDictionary<Type, ShapeCheck> shapes = new();

    static readonly JsonSerializerOptions options = new() {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { WithNonPublicMembers } },
    };

    public static string Write<T>(T entity) where T : class {
        if (ShapeOf(typeof(T)).Error is { } error) {
            throw new InvalidDataException(error);
        }
        return JsonSerializer.Serialize(entity, options);
    }

    public static T Read<T>(string text) where T : class {
        if (ShapeOf(typeof(T)).Error is { } error) {
            throw new FormatException(error);
        }
        try {
            return JsonSerializer.Deserialize<T>(text, options) ?? throw new FormatException("the file holds no entity.");
        } catch (TargetInvocationException e) when (e.InnerException is { } inner) {
            throw new FormatException(inner.Message, inner);
        } catch (Exception e)
            when (e is JsonException or NotSupportedException or ArgumentException or InvalidOperationException) {
            throw new FormatException(e.Message, e);
        }
    }

    static ShapeCheck ShapeOf(Type type) => shapes.GetOrAdd(type, CheckShape);

    static ShapeCheck CheckShape(Type type) {
        if (type.GetConstructors().Length == 0 && EmptyConstructorOf(type) is null) {
            return new ShapeCheck(
                $"{type.Name} has no public constructor and no constructor with no parameters. "
                + $"Add a constructor with no parameters to {type.Name}: a private one is sufficient.");
        }
        var written = new HashSet<string>(options.GetTypeInfo(type).Properties
            .Select(property => property.AttributeProvider).OfType<PropertyInfo>().Select(member => member.Name));
        foreach (var field in FieldsOf(type).Where(field => PropertyOfBacking(field) is not { } name || !written.Contains(name))) {
            return new ShapeCheck(
                $"the field {field.Name} of {type.Name} holds state that no written property covers. "
                + "Give the state a property with a getter and a setter (a private setter is sufficient), or remove the field.");
        }
        return new ShapeCheck(null);
    }

    static IEnumerable<FieldInfo> FieldsOf(Type type) {
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType) {
            foreach (var field in current.GetFields(Declared)) {
                yield return field;
            }
        }
    }

    static string? PropertyOfBacking(FieldInfo field) =>
        field.Name.StartsWith(BackingStart, StringComparison.Ordinal) && field.Name.EndsWith(BackingEnd, StringComparison.Ordinal)
            ? field.Name.Substring(BackingStart.Length, field.Name.Length - BackingStart.Length - BackingEnd.Length)
            : null;

    static ConstructorInfo? EmptyConstructorOf(Type type) => type.GetConstructor(Instance, null, Type.EmptyTypes, null);

    static void WithNonPublicMembers(JsonTypeInfo info) {
        if (info.Kind != JsonTypeInfoKind.Object) {
            return;
        }
        if (info.CreateObject is null && info.Type.GetConstructors().Length == 0 && EmptyConstructorOf(info.Type) is { } empty) {
            info.CreateObject = () => empty.Invoke(null);
        }
        foreach (var property in info.Properties.ToList()) {
            if (property.AttributeProvider is not PropertyInfo member) {
                continue;
            }
            if (property.Set is null) {
                if (member.GetSetMethod(true) is { } setter) {
                    property.Set = (target, value) => setter.Invoke(target, [value]);
                } else if (BackingFieldOf(member) is { } backing) {
                    property.Set = backing.SetValue;
                } else {
                    info.Properties.Remove(property);
                    continue;
                }
            }
            if (IsEntityId(member)) {
                property.IsRequired = true;
            }
        }
    }

    static FieldInfo? BackingFieldOf(PropertyInfo member) =>
        member.DeclaringType?.GetField(BackingStart + member.Name + BackingEnd, Declared);

    static bool IsEntityId(PropertyInfo member) =>
        member.DeclaringType is { IsGenericType: true } declaring
        && declaring.GetGenericTypeDefinition() == typeof(Entity<>)
        && member.Name == nameof(Entity<object>.Id);

    readonly record struct ShapeCheck(string? Error);
}
