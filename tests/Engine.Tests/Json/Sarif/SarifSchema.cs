using System.Text.Json.Nodes;
using Tests.Shared;

namespace Engine.Tests.Json.Sarif;

// A small check of a JSON value against the official SARIF 2.1.0 schema (draft-04): $ref, type, enum, required,
// properties, additionalProperties false, items and minimum. It returns the path and the reason of each problem.
static class SarifSchema {
    static readonly JsonObject schema = (JsonObject)JsonNode.Parse(
        File.ReadAllText(Repo.Path("tests", "Engine.Tests", "Json", "Sarif", "sarif-schema-2.1.0.json")))!;

    public static IReadOnlyList<string> Problems(string json) {
        var problems = new List<string>();
        Check(JsonNode.Parse(json), schema, "$", problems);
        return problems;
    }

    static void Check(JsonNode? value, JsonObject rule, string path, List<string> problems) {
        if (rule["$ref"]?.GetValue<string>() is { } reference) {
            Check(value, (JsonObject)schema["definitions"]![reference.Split('/')[^1]]!, path, problems);
            return;
        }
        if (rule["enum"] is JsonArray options && !options.Any(o => JsonNode.DeepEquals(o, value))) {
            problems.Add($"{path}: {value?.ToJsonString()} is not in the enum");
        }
        var types = rule["type"] switch {
            JsonArray several => several.Select(t => t!.GetValue<string>()).ToList(),
            JsonValue one => [one.GetValue<string>()],
            _ => new List<string>(),
        };
        if (types.Count > 0 && !types.Any(type => Is(value, type))) {
            problems.Add($"{path}: not a {string.Join(" or ", types)}");
            return;
        }
        if (rule["minimum"]?.GetValue<int>() is { } minimum && value is JsonValue number && number.GetValue<int>() < minimum) {
            problems.Add($"{path}: less than {minimum}");
        }
        if (value is JsonObject item) {
            Object(item, rule, path, problems);
        }
        if (value is JsonArray list && rule["items"] is JsonObject items) {
            for (var i = 0; i < list.Count; i++) {
                Check(list[i], items, $"{path}[{i}]", problems);
            }
        }
    }

    static void Object(JsonObject item, JsonObject rule, string path, List<string> problems) {
        var properties = rule["properties"] as JsonObject;
        foreach (var name in (rule["required"] as JsonArray ?? []).Select(n => n!.GetValue<string>()).Where(n => !item.ContainsKey(n))) {
            problems.Add($"{path}: no {name}");
        }
        foreach (var (name, child) in item) {
            if (properties?[name] is JsonObject known) {
                Check(child, known, $"{path}.{name}", problems);
            } else if (rule["additionalProperties"] is JsonObject other) {
                Check(child, other, $"{path}.{name}", problems);
            } else if (rule["additionalProperties"] is JsonValue allowed && !allowed.GetValue<bool>()) {
                problems.Add($"{path}: {name} is not allowed");
            }
        }
    }

    static bool Is(JsonNode? value, string type) => type switch {
        "object" => value is JsonObject,
        "array" => value is JsonArray,
        "string" => value is JsonValue s && s.TryGetValue<string>(out _),
        "integer" => value is JsonValue i && i.TryGetValue<int>(out _),
        "boolean" => value is JsonValue b && b.TryGetValue<bool>(out _),
        "null" => value is null,
        _ => true,
    };
}
