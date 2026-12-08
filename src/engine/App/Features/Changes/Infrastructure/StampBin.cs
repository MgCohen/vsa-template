namespace Changes.Infrastructure;

using Facts.Domain.Shared;
using Facts.Infrastructure;
using Umpire.CheckModel;
using Umpire.Config;
using Umpire.Engine.Versions;
using Umpire.IO;

public static class StampBin {
    const string DefinitionKeyFolder = "umpire-definitions/";

    public static IReadOnlyList<StampInput> Of(
        BlockEntry block, BinIndex bin, string root, IReadOnlyList<string> ignoredFolders,
        IReadOnlyList<string> definitionEntries) {
        var definitions = DefinitionDlls.Of(bin.Bin, definitionEntries);
        var dlls = bin.AppDlls(block.Folder, [])
            .Concat(bin.Dlls.Where(dll => dll.Definitions.Count > 0 || IsAssemblyOf(dll, block.Type?.Assembly) || IsAssemblyOf(dll, block.Packed?.Assembly)))
            .Select(dll => dll.Path)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(dll => new StampInput("dll|" + PathText.SlashOf(bin.Bin, dll), FileContent.Hash(dll)))
            .Concat(definitions.Select(dll => new StampInput("dll|" + DefinitionKey(dll), FileContent.Hash(dll))));
        var slots = VersionSlots.InApp(block.Folder).SelectMany(file => file.Slots).Concat(VersionSlots.InBin(bin.Bin))
            .Select(slot => new StampInput($"version|{slot.File}|{slot.Package}", slot.Text ?? ""));
        var folders = DefinitionFolder.WithSource(block.Folder, ignoredFolders)
            .Select(folder => new StampInput("definition folder|" + PathText.SlashOf(root, folder), ""));
        var binFacts = Directory.Exists(bin.Bin)
            ? Directory.GetFiles(bin.Bin, "*" + StateLayout.FactsExtension)
            : Array.Empty<string>();
        var facts = binFacts
            .Select(file => new StampInput("facts|" + PathText.SlashOf(bin.Bin, file), FileContent.Hash(file)))
            .Concat(definitions.Select(DefinitionDlls.FactsOf).Where(File.Exists)
                .Select(file => new StampInput("facts|" + DefinitionKey(file), FileContent.Hash(file))));
        var own = DefinitionFolder.Of(block.Folder, ignoredFolders);
        return [.. dlls, .. facts, .. slots, .. folders,
            new StampInput("own definition folder", $"{own.HasSource}|{own.HasProject}")];
    }

    static string DefinitionKey(string file) => DefinitionKeyFolder + Path.GetFileName(file);

    static bool IsAssemblyOf(BinDll dll, string? assembly) =>
        assembly is not null && string.Equals(dll.Name, assembly, StringComparison.OrdinalIgnoreCase);
}
