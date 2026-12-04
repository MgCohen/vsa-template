namespace Umpire.CheckModel.Export;

using Umpire.Config;
using Api = Umpire.Architecture;

public static class ArchitectureFile {
    public static string Write(Api.Architecture architecture, string stateFolder) {
        var file = new StateLayout(Path.GetFullPath(stateFolder)).ArchitectureFile(architecture.GetType().FullName!);
        StateFile.Save(file, Of(architecture).Write(), touch: true);
        return file;
    }

    public static DefinitionData Of(Api.Architecture architecture) => DefinitionExport.Of(new Api.ResolvedArchitecture(architecture));
}
