namespace CheckModel.Tests;

using Facts.Infrastructure.Json;
using StateHelpers;
using Umpire.CheckModel;

static class DefinitionJson {
    public static string Write(this DefinitionData data) => StateText.Definition(data);

    public static string Write(this DefinitionData data, string id) =>
        StateText.Definition(id, data);

    public static DefinitionData Read(string text) => DefinitionFiles.Read(JsonFiles.Default, text).Data;

    public static bool IsCurrent(string text) => DefinitionFiles.IsCurrent(JsonFiles.Parse(text));
}
