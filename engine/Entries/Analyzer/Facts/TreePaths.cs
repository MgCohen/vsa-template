namespace UmpireEngine;

using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

// The full path of a source file of the compilation. Unity gives the compiler paths relative to the project root. A relative
// path that names a file in the base folder is a source file; another relative path is the hint path of a source generator
// (no file on disk). The base folder comes from the compilation, not from the process: with /shared the compile runs in the
// VBCSCompiler server, and the working folder of that process is not the project root.
static class TreePaths {
    const string UnityAdditionalFile = ".UnityAdditionalFile.txt";
    static readonly ConditionalWeakTable<Compilation, string> bases = new();

    // The order: the base directory of the source resolver (the working folder of the compiler client, also with /shared),
    // the Unity additional file (its text is the project root), the working folder of the process.
    public static string BaseOf(Compilation compilation, AnalyzerOptions? options = null) =>
        bases.GetValue(compilation, c => ResolverBase(c) ?? UnityBase(options) ?? Directory.GetCurrentDirectory());

    public static string? Source(string path, string baseFolder) {
        if (path.Length == 0) {
            return null;
        }
        if (Path.IsPathRooted(path)) {
            return Path.GetFullPath(path);
        }
        var full = Path.GetFullPath(Path.Combine(baseFolder, path));
        return File.Exists(full) ? full : null;
    }

    // A source file that exists on disk. A tree of a source generator has a rooted path in the -out folder of the compiler
    // (Unity: Library/Bee/artifacts/...) and no file, so it is not a source folder of the project.
    public static string? OnDisk(string path, string baseFolder) =>
        Source(path, baseFolder) is { } full && File.Exists(full) ? full : null;

    static string? ResolverBase(Compilation compilation) =>
        compilation.Options.SourceReferenceResolver is SourceFileResolver { BaseDirectory: { Length: > 0 } folder } ? folder : null;

    static string? UnityBase(AnalyzerOptions? options) {
        var file = options?.AdditionalFiles.FirstOrDefault(f => f.Path.EndsWith(UnityAdditionalFile, StringComparison.OrdinalIgnoreCase));
        var text = file?.GetText()?.ToString().Split('\n')[0].Trim();
        return text is { Length: > 0 } && Directory.Exists(text) ? text : null;
    }
}
