namespace Umpire.CheckModel;

using System.Collections.Concurrent;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

static class SourceSearch {
    static readonly ConcurrentDictionary<string, Tree> Trees = new(StringComparer.OrdinalIgnoreCase);

    public static SourcePosition? Find(string file, string name) {
        if (Root(file) is not { } root) {
            return null;
        }
        var identifier = root.DescendantNodes().Select(Identifier).FirstOrDefault(token => token.ValueText == name);
        if (identifier == default) {
            return null;
        }
        var start = identifier.GetLocation().GetLineSpan().StartLinePosition;
        return new SourcePosition(start.Line + 1, start.Character + 1);
    }

    static SyntaxToken Identifier(SyntaxNode node) => node switch {
        BaseTypeDeclarationSyntax type => type.Identifier,
        DelegateDeclarationSyntax method => method.Identifier,
        _ => default,
    };

    static SyntaxNode? Root(string file) {
        try {
            var modified = File.GetLastWriteTimeUtc(file).Ticks;
            if (Trees.TryGetValue(file, out var known) && known.Modified == modified) {
                return known.Root;
            }
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot();
            Trees[file] = new Tree(modified, root);
            return root;
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
            return null;
        }
    }

    sealed record Tree(long Modified, SyntaxNode Root);
}
