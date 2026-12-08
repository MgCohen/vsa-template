namespace Umpire.CheckModel.Export;

using Facts.Infrastructure.Json;
using Umpire.Config;
using Api = Umpire.Architecture;

internal static class DefinitionFile {
    public static string Write(Api.Definition definition, StateLayout layout) {
        var definitions = DefinitionFiles.In(JsonFiles.Default, layout);
        definitions.Touches = true;
        var entry = new DefinitionEntry(definition.GetType().FullName!, Of(definition));
        definitions.Add(entry);
        definitions.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
        return definitions.FileOf(entry.Id);
    }

    public static DefinitionData Of(Api.Definition definition) => DefinitionExport.Of(new Api.ResolvedDefinition(definition));
}
