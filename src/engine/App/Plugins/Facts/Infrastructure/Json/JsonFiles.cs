namespace Facts.Infrastructure.Json;

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Umpire.Vsa.Domain;

public sealed class JsonFiles {
    readonly JsonSerializerOptions options;

    public JsonFiles(IEnumerable<JsonConverter> converters) {
        options = new JsonSerializerOptions {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        foreach (var converter in converters) {
            options.Converters.Add(converter);
        }
    }

    public JsonFileRepository<T, TId> In<T, TId>(string folder, string pattern, Func<TId, string> valueOf)
        where T : Entity<TId>
        where TId : notnull => new(folder, pattern, valueOf, options);
}
