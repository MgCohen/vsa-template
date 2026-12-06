namespace CheckModel.Tests;

using Facts.Infrastructure.Json;
using Umpire.CheckModel;

static class DefinitionJson {
    public static string Write(this DefinitionData data) => DefinitionFiles.Text(JsonFiles.Default, data);

    public static string Write(this DefinitionData data, string id) =>
        DefinitionFiles.Text(JsonFiles.Default, id, data);

    public static DefinitionData Read(string text) => DefinitionFiles.Read(JsonFiles.Default, text).Data;

    public static bool IsCurrent(string text) => DefinitionFiles.IsCurrent(text);
}
