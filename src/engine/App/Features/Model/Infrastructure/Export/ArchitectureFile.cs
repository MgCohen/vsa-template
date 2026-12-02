namespace Umpire.CheckModel.Export;

using Facts.Infrastructure;
using Umpire.Config;
using Umpire.Utility;
using Api = Umpire.Architecture;

// The one writer of State/Architectures/<FullTypeName>.architecture.json: the definition of the architecture, the
// source files of the definition and the kernel. The build of a definition calls it after the definition DLL loads.
public static class ArchitectureFile {
    const string KernelArchitecture = "Umpire.Kernels.Architecture`1";

    public static string Write(Api.Architecture architecture, IReadOnlyList<string> sources, string stateFolder) {
        var state = Path.GetFullPath(stateFolder);
        var file = new StateLayout(state).ArchitectureFile(architecture.GetType().FullName!);
        StateFile.Save(file, Of(architecture, sources, state).Write());
        return file;
    }

    public static Definition Of(Api.Architecture architecture, IReadOnlyList<string> sources, string stateFolder) {
        var root = RootOf(sources, Path.GetFullPath(stateFolder));
        return DefinitionExport.Of(new Api.ResolvedArchitecture(architecture)) with {
            Sources = [.. sources.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(source => Mark(root, source)).OrderBy(mark => mark.Path, StringComparer.Ordinal)],
            Kernel = KernelOf(architecture.GetType()),
        };
    }

    // The folder of the root config whose state folder is this one. The search starts at each source folder, then at the
    // folder above State/, then at each folder in it (a config with path = "../State"). With no root config, the folder above
    // State/.
    static string RootOf(IReadOnlyList<string> sources, string state) {
        var above = Path.GetDirectoryName(state) ?? state;
        var below = Directory.Exists(above) ? Directory.GetDirectories(above) : [];
        foreach (var folder in sources.Select(source => Path.GetDirectoryName(Path.GetFullPath(source))).Append(above).Concat(below)) {
            if (folder is not null && RootConfig.Find(folder) is { } root
                && string.Equals(BlockPath.Full(root.StateFolder), BlockPath.Full(state), RelativePath.Comparison)) {
                return root.Folder;
            }
        }
        return above;
    }

    static FileMark Mark(string root, string file) => new(
        RelativePath.Of(root, file).Replace('\\', '/'), File.Exists(file) ? DiskFiles.Hash(file) : "", 0);

    static string? KernelOf(Type type) {
        for (Type? current = type; current is not null; current = current.BaseType) {
            if (current.IsGenericType && current.GetGenericTypeDefinition().FullName == KernelArchitecture) {
                return current.GetGenericArguments()[0].FullName;
            }
        }
        return null;
    }
}
