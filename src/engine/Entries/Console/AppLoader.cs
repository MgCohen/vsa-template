namespace UmpireEngine;

using System.Reflection;
using System.Runtime.Loader;
using Facts.Domain.Shared;
using Facts.Infrastructure;
using Umpire.Architecture;

public sealed class AppLoader : AssemblyLoadContext, IDefinitionLoader {
    readonly IReadOnlyList<string> folders;
    readonly IReadOnlyDictionary<string, string> definitions;
    readonly AssemblyDependencyResolver? resolver;
    readonly string bin;

    public AppLoader(
        string bin, IReadOnlyList<string>? references = null, IReadOnlyList<string>? definitionEntries = null)
        : base("umpire-app", isCollectible: false) {
        folders = [.. references ?? [], .. SharedFrameworks.Web() is { } web ? [web] : Array.Empty<string>()];
        definitions = DefinitionDlls.Of(bin, definitionEntries ?? [])
            .ToDictionary(dll => Path.GetFileNameWithoutExtension(dll), StringComparer.OrdinalIgnoreCase);
        this.bin = bin;
        var main = Directory.GetFiles(bin, "*.deps.json")
            .Select(deps => Path.Combine(bin, Path.GetFileName(deps)[..^".deps.json".Length] + ".dll"))
            .FirstOrDefault(File.Exists);
        resolver = main is null ? null : new AssemblyDependencyResolver(main);
    }

    public bool TakesPacked(TypeName name) => PackedConstructor(TypeOf(name)) is not null;

    public Definition CreateDefinition(TypeName name, TypeName? packed = null) {
        var type = TypeOf(name);
        if (packed is null) {
            return (Definition)Activator.CreateInstance(type)!;
        }
        var withPacked = PackedConstructor(type)
            ?? throw new InvalidOperationException($"{type.FullName} has no public constructor with one {nameof(Definition)} parameter.");
        return (Definition)withPacked.Invoke([CreateDefinition(packed)]);
    }

    protected override Assembly? Load(AssemblyName assemblyName) {
        if (SharedAssemblies.Contains(assemblyName.Name!)) {
            return null;
        }
        var path = resolver?.ResolveAssemblyToPath(assemblyName)
            ?? InBin(assemblyName.Name + ".dll")
            ?? definitions.GetValueOrDefault(assemblyName.Name!)
            ?? folders.Select(folder => Path.Combine(folder, assemblyName.Name + ".dll")).FirstOrDefault(File.Exists);
        return path is null ? null : LoadFromAssemblyPath(path);
    }

    static ConstructorInfo? PackedConstructor(Type type) => type.GetConstructor([typeof(Definition)]);

    Type TypeOf(TypeName name) =>
        LoadFromAssemblyName(new AssemblyName(name.Assembly)).GetType(name.FullName, throwOnError: true)!;

    string? InBin(string file) => File.Exists(Path.Combine(bin, file)) ? Path.Combine(bin, file) : null;
}
