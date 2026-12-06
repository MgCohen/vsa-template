namespace Umpire.CheckModel.Export;

using Facts.Infrastructure.Json;
using Umpire.Config;
using Api = Umpire.Architecture;

public static class DefinitionFile {
    public static string Write(Api.Definition definition, string stateFolder) {
        var definitions = DefinitionFiles.In(JsonFiles.Default, new StateLayout(Path.GetFullPath(stateFolder)));
        var entry = new DefinitionEntry(definition.GetType().FullName!, Of(definition));
        definitions.Add(entry);
        definitions.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
        return definitions.FileOf(entry.Id);
    }

    public static DefinitionData Of(Api.Definition definition) => DefinitionExport.Of(new Api.ResolvedDefinition(definition));
}
