namespace Umpire.CheckModel.Export;

using Umpire.Config;
using Api = Umpire.Architecture;

public static class ArchitectureFile {
    public static string Write(Api.Definition architecture, string stateFolder) {
        var file = new StateLayout(Path.GetFullPath(stateFolder)).ArchitectureFile(architecture.GetType().FullName!);
        StateFile.Save(file, Of(architecture).Write(), touch: true);
        return file;
    }

    public static DefinitionData Of(Api.Definition architecture) => DefinitionExport.Of(new Api.ResolvedDefinition(architecture));
}
