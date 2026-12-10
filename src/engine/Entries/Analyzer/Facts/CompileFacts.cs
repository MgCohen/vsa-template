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
    readonly Dictionary<TypeName, Lazy<IReadOnlyList<AppReference>>> references = [];
    readonly IReadOnlyList<CompiledFile> files;
    readonly IReadOnlyList<UnplacedType> unplaced;

    public CompileFacts(Compilation compilation, string block, string? projectFolder = null) {
        this.compilation = compilation;
        this.block = block;
        folder = projectFolder ?? FolderOf(compilation, block);
        places = new SourcePlaces(block, folder, TreePaths.BaseOf(compilation));
        var types = new List<TypeFile>();
        foreach (var type in Symbols.TypesOf(compilation.Assembly.GlobalNamespace).Where(t => !IsPackageType(t))) {
            types.AddRange(Declarations(type));
            references[Symbols.NameOf(type)] = new(() => ReferenceReader.Read(type, places, tree => compilation.GetSemanticModel(tree)));
        }
        var byFile = types.ToLookup(t => t.File, t => t.Facts);
        files = [.. Trees().Select(tree => FactsOf(tree, byFile))];
        unplaced = [.. Unplaced(types).OrderBy(u => u.Name, StringComparer.Ordinal)];
        Declared = Rows(files);
    }

    public string Name => compilation.AssemblyName ?? "";

    public string? Folder => folder;

    public ProjectFacts Declared { get; }

    public CurrentProject Current => new(Declared, References);

    public IReadOnlyList<CompiledFile> Files => files;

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

    public IReadOnlyList<AppReference> References(TypeName type) => references.TryGetValue(type, out var found) ? found.Value : [];

    public ProjectFacts Full() => Rows(WithReferences());

    internal IReadOnlyList<CompiledFile> WithReferences() => [.. files.Select(file => file with {
        Types = [.. file.Types.Select(type => type with {
            References = [.. References(type.Name).Where(r => BlockPath.Of(block, r.File) == file.Path).Select(r => r.Fact)],
        })],
    })];

    ProjectFacts Rows(IReadOnlyList<CompiledFile> compiled) => FactsRows.Of(Name, compiled, unplaced) with {
        References = [.. compilation.ReferencedAssemblyNames.Select(a => a.Name).Distinct().OrderBy(n => n, StringComparer.Ordinal)
            .Select(name => new ProjectReference(name))],
    };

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

    IEnumerable<UnplacedType> Unplaced(List<TypeFile> types) {
        var placed = new HashSet<TypeName>(types.Select(t => t.Facts.Name));
        return Symbols.TypesOf(compilation.Assembly.GlobalNamespace).Where(HasNoFilePart)
            .Where(t => !placed.Contains(Symbols.NameOf(t))).Select(t => new UnplacedType(Symbols.NameOf(t).FullName));
    }

    IEnumerable<SyntaxTree> Trees() => compilation.SyntaxTrees
        .Where(tree => places.FileOf(tree) is { Length: > 0 } file
            && !IgnoredFolders.IsInBuildOutput(BlockPath.Of(block, file)))
        .GroupBy(places.FileOf, StringComparer.OrdinalIgnoreCase).Select(group => group.OrderByDescending(t => IsOwnFile(compilation, t, group.Key)).First());

    CompiledFile FactsOf(SyntaxTree tree, ILookup<string, TypeFacts> byFile) {
        var file = places.FileOf(tree);
        return new CompiledFile(BlockPath.Of(block, file), places.IsGenerated(tree), [.. byFile[file]]);
    }

    IEnumerable<TypeFile> Declarations(INamedTypeSymbol type) {
        var files = type.Locations.Where(l => l.SourceTree is not null)
            .GroupBy(l => places.FileOf(l.SourceTree!)).Where(g => g.Key.Length > 0)
            .OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
        var content = new ContentReader(type, places);
        foreach (var file in files) {
            var position = places.PositionOf(file.First());
            yield return new TypeFile(file.Key, new TypeFacts(
                Symbols.NameOf(type),
                new TypeLocation(
                    type.ContainingNamespace is { IsGlobalNamespace: false } space ? space.ToDisplayString() : "",
                    position.Line, position.Column, type.ContainingType is { } outer ? Symbols.NameOf(outer).FullName : null),
                content.Read(file.Key, file == files[0]), []));
        }
    }
}
