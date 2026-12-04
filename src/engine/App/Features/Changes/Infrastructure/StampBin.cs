namespace Changes.Infrastructure;

using Facts.Domain.Shared;
using Facts.Infrastructure;
using Umpire.CheckModel;
using Umpire.Config;
using Umpire.Engine.Versions;
using Umpire.Utility;

public static class StampBin {
    public static IReadOnlyList<StampInput> Of(BlockEntry block, BinIndex bin, string root, IReadOnlyList<string> ignoredFolders) {
        var dlls = bin.AppDlls(block.Folder, [])
            .Concat(bin.Dlls.Where(dll => dll.Definitions.Count > 0 || IsAssemblyOf(dll, block.Type?.Assembly) || IsAssemblyOf(dll, block.Packed?.Assembly)))
            .Select(dll => dll.Path)
            .Concat(Files(BinReader.DefinitionsFolder(bin.Bin)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(dll => new StampInput("dll|" + Relative(bin.Bin, dll), FileContent.Hash(dll)));
        var slots = VersionSlots.InApp(block.Folder).SelectMany(file => file.Slots).Concat(VersionSlots.InBin(bin.Bin))
            .Select(slot => new StampInput($"version|{slot.File}|{slot.Package}", slot.Text ?? ""));
        var folders = DefinitionFolder.WithSource(block.Folder, ignoredFolders)
            .Select(folder => new StampInput("definition folder|" + Relative(root, folder), ""));
        var facts = new[] { bin.Bin, BinReader.DefinitionsFolder(bin.Bin) }.Where(Directory.Exists)
            .SelectMany(folder => Directory.GetFiles(folder, "*" + StateLayout.FactsExtension))
            .Select(file => new StampInput("facts|" + Relative(bin.Bin, file), FileContent.Hash(file)));
        var own = DefinitionFolder.Of(block.Folder, ignoredFolders);
        return [.. dlls, .. facts, .. slots, .. folders, new StampInput("own definition folder", $"{own.HasSource}|{own.HasProject}")];
    }

    static string[] Files(string folder) => Directory.Exists(folder) ? Directory.GetFiles(folder, "*.dll") : [];

    static string Relative(string root, string path) => RelativePath.Of(root, path).Replace('\\', '/');

    static bool IsAssemblyOf(BinDll dll, string? assembly) =>
        assembly is not null && string.Equals(dll.Name, assembly, StringComparison.OrdinalIgnoreCase);
}
