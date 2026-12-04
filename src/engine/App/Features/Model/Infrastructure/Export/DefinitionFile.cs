namespace Umpire.CheckModel.Export;

using Umpire.Config;
using Api = Umpire.Architecture;

public static class DefinitionFile {
    public static string Write(Api.Definition definition, string stateFolder) {
        var file = new StateLayout(Path.GetFullPath(stateFolder)).DefinitionFile(definition.GetType().FullName!);
        StateFile.Save(file, Of(definition).Write(), touch: true);
        return file;
    }

    public static DefinitionData Of(Api.Definition definition) => DefinitionExport.Of(new Api.ResolvedDefinition(definition));
}
