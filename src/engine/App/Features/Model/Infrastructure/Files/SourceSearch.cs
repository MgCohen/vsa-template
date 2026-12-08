namespace Umpire.CheckModel;

using System.Collections.Concurrent;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

static class SourceSearch {
    static readonly ConcurrentDictionary<string, Declarations> Files = new(StringComparer.OrdinalIgnoreCase);

    public static SourcePosition? Find(string file, string name) =>
        DeclarationsOf(file) is { } declarations && declarations.Positions.TryGetValue(name, out var position)
            ? position
            : null;

    static Declarations? DeclarationsOf(string file) {
        try {
            var modified = File.GetLastWriteTimeUtc(file).Ticks;
            if (Files.TryGetValue(file, out var known) && known.Modified == modified) {
                return known;
            }
            var positions = new Dictionary<string, SourcePosition>(StringComparer.Ordinal);
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot();
            foreach (var identifier in root.DescendantNodes().Select(Identifier)) {
                if (identifier != default && !positions.ContainsKey(identifier.ValueText)) {
                    var start = identifier.GetLocation().GetLineSpan().StartLinePosition;
                    positions[identifier.ValueText] = new SourcePosition(start.Line + 1, start.Character + 1);
                }
            }
            return Files[file] = new Declarations(modified, positions);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
            return null;
        }
    }

    static SyntaxToken Identifier(SyntaxNode node) => node switch {
        BaseTypeDeclarationSyntax type => type.Identifier,
        DelegateDeclarationSyntax method => method.Identifier,
        _ => default,
    };

    sealed record Declarations(long Modified, IReadOnlyDictionary<string, SourcePosition> Positions);
}
