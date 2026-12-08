namespace Facts.Infrastructure.Json;

using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Umpire.Architecture;
using Umpire.CheckModel;
using Umpire.Messages.Contracts;
using Umpire.Serialization;

sealed class NodeConverter : Converter<IDataNode> {
    const string TypeKey = "type";
    const string WordsField = "Words";

    static readonly ConcurrentDictionary<Type, PropertyInfo[]> properties = new();

    readonly IReadOnlyList<NodeForm> forms = [.. TypesOf(typeof(IDataNode).Assembly).Select(FormOf).OfType<NodeForm>()];

    internal static string KeyOf(string name, JsonSerializerOptions options) =>
        options.PropertyNamingPolicy?.ConvertName(name) ?? name;

    protected override Result<Type> GetType(SerializerContext context) {
        if (context.Content is not JsonNode) {
            context.Content = context.Format.Read(context.Content);
        }
        if (WordOf(context.Content) is not { } word) {
            return new Error("value.not_valid", $"A {context.Base.Name} is a word or an object with a {TypeKey}.");
        }
        return forms.FirstOrDefault(f => context.Base.IsAssignableFrom(f.Type) && f.Words.Contains(word)) is { } form
            ? form.Type
            : new Error("value.not_valid", $"{word} is not a {context.Base.Name}.");
    }

    protected override Result<JsonNode> GetValues(Type type, SerializerContext context) {
        var values = context.Content is JsonObject node
            ? (JsonObject)node.DeepClone()
            : new JsonObject { [TypeKey] = WordOf(context.Content) };
        foreach (var parameter in ParametersOf(type)) {
            var key = KeyOf(parameter.Name!, context.Format.ReadOptions);
            if (values[key] is null && MissingOf(parameter.ParameterType) is { } missing) {
                values[key] = missing;
            }
        }
        return values;
    }

    protected override JsonNode? ToNode(IDataNode value, JsonSerializerOptions options) {
        var node = (JsonObject)base.ToNode(value, options)!;
        foreach (var property in PropertiesOf(value.GetType())) {
            if (!IsWritten(property.GetValue(value))) {
                node.Remove(KeyOf(property.Name, options));
            }
        }
        return node.Count == 1 && node.ContainsKey(TypeKey) ? JsonValue.Create(value.Type) : node;
    }

    static string? WordOf(object? content) => content switch {
        JsonValue value when value.TryGetValue<string>(out var word) => word,
        JsonObject node when node[TypeKey] is JsonValue type && type.TryGetValue<string>(out var word) => word,
        _ => null,
    };

    static PropertyInfo[] PropertiesOf(Type type) => properties.GetOrAdd(type, t =>
        [.. ParametersOf(t).Select(parameter => t.GetProperty(parameter.Name!)!)]);

    static ParameterInfo[] ParametersOf(Type type) => JsonFiles.WidestConstructorOf(type)?.GetParameters() ?? [];

    static IEnumerable<Type> TypesOf(Assembly assembly) {
        try {
            return assembly.GetTypes();
        } catch (ReflectionTypeLoadException e) {
            return e.Types.OfType<Type>();
        }
    }

    static JsonNode? MissingOf(Type type) =>
        type == typeof(bool) ? false
        : type == typeof(IReadOnlyDictionary<string, string>) ? new JsonObject()
        : type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IReadOnlyTagSet<>)
            || type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>)) ? new JsonArray()
        : null;

    static bool IsWritten(object? value) => value switch {
        null => false,
        bool flag => flag,
        string => true,
        IEnumerable list => list.GetEnumerator().MoveNext(),
        _ => true,
    };

    static NodeForm? FormOf(Type type) =>
        !type.IsAbstract && typeof(IDataNode).IsAssignableFrom(type)
            && type.GetField(WordsField, BindingFlags.Public | BindingFlags.Static)?.GetValue(null)
                is IReadOnlyList<string> words
            ? new NodeForm(type, words)
            : null;

    sealed record NodeForm(Type Type, IReadOnlyList<string> Words);
}
