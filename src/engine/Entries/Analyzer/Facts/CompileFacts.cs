namespace UmpireEngine;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Facts.Infrastructure;
using Umpire.CheckModel;
using Umpire.IO;

public sealed class CompileFacts : IModelFacts {
    readonly Compilation compilation;
    readonly string block;
    readonly SourcePlaces places;
    readonly string? folder;
    readonly Dictionary<TypeName, Lazy<IReadOnlyList<FileUse>>> uses = [];
    readonly List<DeclaredType> declared = [];
    readonly IReadOnlyList<TreeFile> trees;
    readonly IReadOnlyList<string> unplaced;

    public CompileFacts(Compilation compilation, string block, string? projectFolder = null) {
        this.compilation = compilation;
        this.block = block;
        folder = projectFolder ?? FolderOf(compilation, block);
        places = new SourcePlaces(block, folder, TreePaths.BaseOf(compilation));
        foreach (var type in Symbols.TypesOf(compilation.Assembly.GlobalNamespace).Where(t => !IsPackageType(t))) {
            var files = type.Locations.Where(l => l.SourceTree is not null).Select(l => places.FileOf(l.SourceTree!))
                .Where(f => f.Length > 0).Distinct().OrderBy(f => f, StringComparer.Ordinal).ToList();
            if (files.Count > 0) {
                declared.Add(new DeclaredType(new RowReader(type, places), files));
            }
            uses[Symbols.NameOf(type)] = new(() => ReferenceReader.Read(type, places, tree => compilation.GetSemanticModel(tree)));
        }
        trees = [.. Trees().Select(tree => new TreeFile(places.FileOf(tree), BlockPath.Of(block, places.FileOf(tree)), places.IsGenerated(tree)))];
        unplaced = [.. Unplaced().OrderBy(u => u, StringComparer.Ordinal)];
        Declared = Rows(false);
    }

    public string Name => compilation.AssemblyName ?? "";

    public string? Folder => folder;

    public ProjectFacts Declared { get; }

    public ProjectFacts Current => Declared;

    public string? KernelDefinition => KernelDefinitionReader.Read(compilation);

    public IReadOnlyList<string> Kernels => KernelDefinitionReader.Kernels(compilation);

    public static Location LocationOf(Compilation compilation, string? file, int lineNumber, int column) {
        var tree = compilation.SyntaxTrees.FirstOrDefault(t => IsOwnFile(compilation, t, file));
        var line = new LinePosition(lineNumber - 1, column - 1);
        if (tree is not null && line.Line < tree.GetText().Lines.Count && line.Character <= tree.GetText().Lines[line.Line].Span.Length) {
            return tree.GetRoot().FindToken(tree.GetText().Lines.GetPosition(line)).GetLocation();
        }
        return file is { } path ? Location.Create(path, default, new LinePositionSpan(line, line)) : Location.None;
    }

    public ProjectFacts Full() => Rows(true);

    public ProjectFacts Library(string root, Func<string, string> pathOf) {
        var mapped = trees.ToDictionary(t => t.Key, t => pathOf(BlockPath.In(root, t.Path)).Replace('\\', '/'), StringComparer.Ordinal);
        var rows = new FactsRows(Name, DeclaredNames());
        foreach (var type in Placed()) {
            var paths = type.Files.Select(file => mapped[file]);
            type.Reader.Write(rows, new PlacedType(type.Files, type.First, [.. paths]), new RowParts(false, []));
        }
        var files = trees.GroupBy(t => mapped[t.Key]).Select(g => new FileFacts(g.Key, false, g.Any(t => HasType(t.Key))));
        return rows.Facts(files);
    }

    ProjectFacts Rows(bool withUses) {
        var byKey = trees.ToDictionary(t => t.Key, StringComparer.Ordinal);
        var rows = new FactsRows(Name, DeclaredNames());
        foreach (var type in Placed()) {
            var paths = type.Files.Where(file => !byKey[file].IsGenerated).Select(file => byKey[file].Path).ToList();
            var found = withUses ? UsesIn(type.Reader.Name, paths) : [];
            type.Reader.Write(rows, new PlacedType(type.Files, type.First, paths), new RowParts(true, found));
        }
        foreach (var name in unplaced) {
            rows.Unplaced(name);
        }
        return rows.Facts(trees.Select(t => new FileFacts(t.Path, t.IsGenerated, HasType(t.Key)))) with {
            References = [.. compilation.ReferencedAssemblyNames.Select(a => a.Name).Distinct().OrderBy(n => n, StringComparer.Ordinal)
                .Select(name => new ProjectReference(name))],
        };
    }

    IReadOnlyList<TypeName> UsesIn(TypeName type, IReadOnlyList<string> paths) =>
        uses.TryGetValue(type, out var found)
            ? [.. found.Value.Where(u => paths.Contains(BlockPath.Of(block, u.File), StringComparer.Ordinal)).Select(u => u.Target)]
            : [];

    IEnumerable<TypeName> DeclaredNames() => declared.Where(d => d.Files.Any(IsTree)).Select(d => d.Reader.Name);

    IEnumerable<PlacedDeclaration> Placed() {
        var index = trees.Select((tree, i) => new TreeIndex(tree.Key, i)).ToDictionary(t => t.Key, t => t.Index, StringComparer.Ordinal);
        return declared.Where(d => !FactsRows.IsCompilerMade(d.Reader.Name))
            .Select(d => new PlacedDeclaration(d.Reader, [.. d.Files.Where(index.ContainsKey)], d.Files[0]))
            .Where(d => d.Files.Count > 0)
            .OrderBy(d => d.Files.Min(f => index[f]));
    }

    bool IsTree(string file) => trees.Any(t => t.Key == file);

    bool HasType(string file) => declared.Any(d => d.Files.Contains(file, StringComparer.Ordinal));

    static string? FolderOf(Compilation compilation, string block) {
        var folders = compilation.SyntaxTrees.Select(t => TreePaths.OnDisk(t.FilePath, TreePaths.BaseOf(compilation)))
            .OfType<string>()
            .Where(f => !IgnoredFolders.IsInBuildOutput(BlockPath.Of(block, f)))
            .Select(f => Path.GetDirectoryName(f)!).ToList();
        var shortest = folders.OrderBy(f => f.Length).FirstOrDefault();
        return shortest is null
            ? null
            : FolderWalk.FindFolder(shortest, common => folders.All(f => f == common || BlockPath.IsUnder(common, f)));
    }

    static bool IsOwnFile(Compilation compilation, SyntaxTree tree, string? file) =>
        TreePaths.Source(tree.FilePath, TreePaths.BaseOf(compilation)) is { } full && PathText.Equal(full, file);

    bool IsPackageType(INamedTypeSymbol type) =>
        type.Locations.All(l => l.SourceTree is { } tree && places.IsPackageSource(tree));

    bool HasNoFilePart(INamedTypeSymbol type) =>
        type.Locations.Any(l => l.SourceTree is null || places.FileOf(l.SourceTree).Length == 0);

    IEnumerable<string> Unplaced() {
        var placed = new HashSet<TypeName>(declared.Select(d => d.Reader.Name));
        return Symbols.TypesOf(compilation.Assembly.GlobalNamespace).Where(HasNoFilePart)
            .Where(t => !placed.Contains(Symbols.NameOf(t))).Select(t => Symbols.NameOf(t).FullName);
    }

    IEnumerable<SyntaxTree> Trees() => compilation.SyntaxTrees
        .Where(tree => places.FileOf(tree) is { Length: > 0 } file
            && !IgnoredFolders.IsInBuildOutput(BlockPath.Of(block, file)))
        .GroupBy(places.FileOf, StringComparer.OrdinalIgnoreCase).Select(group => group.OrderByDescending(t => IsOwnFile(compilation, t, group.Key)).First());

    sealed record DeclaredType(RowReader Reader, IReadOnlyList<string> Files);

    sealed record PlacedDeclaration(RowReader Reader, IReadOnlyList<string> Files, string First);

    sealed record TreeFile(string Key, string Path, bool IsGenerated);

    sealed record TreeIndex(string Key, int Index);
}
