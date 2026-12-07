namespace Umpire.Hosts.Web;

using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;

static class HttpValues {
    internal static async Task<JsonObject> Read(HttpRequest request, CancellationToken ct) {
        var values = await Body(request, ct) ?? new JsonObject();
        foreach (var (key, query) in request.Query) {
            if (!values.Any(pair => string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase))) {
                values[key] = query.ToString();
            }
        }
        return values;
    }

    internal static bool IsReadError(Exception e) => e is JsonException;

    static async Task<JsonObject?> Body(HttpRequest request, CancellationToken ct) {
        if (!HttpMethods.IsPost(request.Method)) {
            return null;
        }
        using var reader = new StreamReader(request.Body);
        var text = await reader.ReadToEndAsync(ct);
        if (string.IsNullOrWhiteSpace(text)) {
            return null;
        }
        return JsonNode.Parse(text) as JsonObject
            ?? throw new JsonException("The body of the request is not a JSON object.");
    }
}
