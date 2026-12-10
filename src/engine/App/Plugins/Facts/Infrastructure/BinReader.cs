namespace Facts.Infrastructure;

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Facts.Domain.Shared;
using Umpire.Architecture;
using Umpire.Config;
using Umpire.IO;

public sealed class BinReader : IDisposable {
    public const string ArchitectureKey = "Umpire.Architecture";
    public const string RootKey = "Umpire.Root";
    const string BlockBase = "Umpire.Architecture.Block`1";
    const string PackDefinition = "Umpire.Kernels.PackDefinition";
    const string KernelDefinitionBase = "Umpire.Kernels.Definition`1";
    const string UmpirePrefix = "Umpire";
    const string DefinitionBase = "Umpire.Architecture.Definition";
    const string MetadataAttribute = "System.Reflection.AssemblyMetadataAttribute";

    readonly string bin;
    readonly string[] dlls;
    readonly ISet<string> projects;
    readonly MetadataLoadContext context;
    readonly ReadOptions options;

    public BinReader(string bin, ReadOptions? options = null) {
        this.bin = bin;
        this.options = options ?? ReadOptions.None;
        dlls = [.. ReferencesFirst(bin, this.options.References, this.options.Definitions)];
        projects = DepsFile.ProjectAssemblies(bin);
        var shared = SharedFrameworks.Folders().SelectMany(folder => Directory.GetFiles(folder, "*.dll"));
        context = new MetadataLoadContext(new PathAssemblyResolver(dlls.Concat(shared)));
    }

    public static IEnumerable<string> ReferencesFirst(
        string bin, IReadOnlyList<string> references, IReadOnlyList<string> definitions) {
        var own = Dlls([bin]).Concat(DefinitionDlls.Of(bin, definitions)).ToList();
        var names = own.Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Dlls(references).Where(dll => !names.Contains(Path.GetFileName(dll))).Concat(own);
    }

    static IEnumerable<string> Dlls(IEnumerable<string> folders) =>
        folders.Where(Directory.Exists)
            .SelectMany(folder => Directory.GetFiles(folder, "*.dll"))
            .DistinctBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);

    public static string? SourceFolder(IEnumerable<Source> sources) {
        var packages = PackageFolder();
        var files = sources.Select(s => Path.GetFullPath(s.File))
            .Where(file => !PathText.IsAtOrUnder(file, packages))
            .ToList();
        if (CommonFolder(files) is not { } all) {
            return null;
        }
        var ignored = RootConfig.IgnoredIn(all);
        return CommonFolder([.. files.Where(file => !ignored.Contains(PathText.Of(all, file)))]) ?? all;
    }

    public BinIndex Index() {
        var read = dlls.Select(Read).OfType<DllRead>().ToList();
        return new BinIndex(bin, [.. read.Select(r => r.Dll)], [.. read.SelectMany(r => r.Entries)]) {
            IgnoredFolders = RootConfig.IgnoredIn(bin, options.IgnoredFolders),
        };
    }

    public BlockEntry Check(BlockEntry entry) =>
        entry is { Problem: null, Form: not EntryForm.App, Definition: { } type } && Problem(type) is { } problem
            ? entry.Names(type.ToString(), problem)
            : entry;

    public string? Problem(TypeName name) {
        try {
            return ProblemOf(name);
        } catch (Exception e) when (e is FileNotFoundException or FileLoadException or TypeLoadException) {
            return $"{name.FullName} does not load: {e.Message}";
        }
    }

    string? ProblemOf(TypeName name) {
        Assembly assembly;
        try {
            assembly = context.LoadFromAssemblyName(name.Assembly);
        } catch (Exception e) when (e is FileNotFoundException or FileLoadException or BadImageFormatException) {
            return $"the build output has no assembly {name.Assembly}";
        }
        var type = assembly.GetType(name.FullName);
        if (type is null) {
            return $"{name.Assembly} has no type {name.FullName}";
        }
        if (Base(type, DefinitionBase) is null) {
            return $"{name.FullName} does not inherit {DefinitionBase}";
        }
        if (type.IsAbstract) {
            return $"{name.FullName} is abstract";
        }
        return type.GetConstructor(Type.EmptyTypes) is null ? $"{name.FullName} has no public constructor with no parameters" : null;
    }

    public void Dispose() => context.Dispose();

    List<AppClass> AppClasses(Assembly assembly, Dictionary<string, Source> sources, List<UnloadedType> unloaded) {
        var found = new List<AppClass>();
        foreach (var type in Types(assembly)) {
            if (type.FullName is not { } name || !sources.TryGetValue(name, out var source)) {
                continue;
            }
            try {
                if (AppClass.KernelsOf(type) is { Count: > 0 } kernels) {
                    found.Add(new AppClass(Name(type), Path.GetFullPath(source.File), [.. kernels.Select(Name)],
                        [.. Bases(kernels[0]).Select(Name)], BaseNames(type)) { IsOpen = type.ContainsGenericParameters });
                }
            } catch (Exception e) when (e is FileNotFoundException or FileLoadException or TypeLoadException) {
                unloaded.Add(new MissingTypes(context).Of(type, Path.GetFullPath(source.File), e));
            }
        }
        return found;
    }

    IEnumerable<ReadDefinition> DefinitionsOf(
        Assembly assembly, Dictionary<string, Source> sources, List<UnloadedType> unloaded) {
        foreach (var type in Types(assembly).Where(IsConcrete)) {
            ReadDefinition? found;
            try {
                found = DefinitionOf(type, sources);
            } catch (Exception e) when (e is FileNotFoundException or FileLoadException or TypeLoadException) {
                if (sources.TryGetValue(type.FullName!, out var source) && unloaded.All(u => u.Type != Name(type))) {
                    unloaded.Add(new MissingTypes(context).Of(type, Path.GetFullPath(source.File), e));
                }
                continue;
            }
            if (found is not null) {
                yield return found;
            }
        }
    }

    static ReadDefinition? DefinitionOf(Type type, Dictionary<string, Source> sources) {
        if (Base(type, DefinitionBase) is null) {
            return null;
        }
        var file = sources.TryGetValue(type.FullName!, out var source) ? Path.GetFullPath(source.File) : null;
        var folder = file is null ? null : DefinitionType.BlockFolder(file);
        var kernelBase = Base(type, KernelDefinitionBase);
        var kernel = kernelBase is null ? null : Name(kernelBase.GetGenericArguments()[0]);
        var entry = kernelBase is null || folder is null
            ? null
            : new BlockEntry(
                folder, EntryForm.Definition, Name(kernelBase) with { FullName = PackDefinition }, file!, Packed: Name(type)) { HasProject = HasProject(folder) };
        var blockFolder = folder is null ? null : DiskPath.Of(folder);
        return new ReadDefinition(new DefinitionType(Name(type), blockFolder, kernel, BaseNames(type)) { Source = file }, entry);
    }

    static BlockEntry AppEntry(AppClass app) {
        var folder = ProjectFolder(Path.GetDirectoryName(app.Source)!);
        return new BlockEntry(folder, EntryForm.App, app.Type, app.Source) { HasProject = HasProject(folder) };
    }

    static bool HasProject(string folder) => Directory.Exists(folder) && Directory.EnumerateFiles(folder, "*.csproj").Any();

    static IEnumerable<BlockEntry> TypeEntries(Assembly assembly, Dictionary<string, Source> sources) {
        foreach (var type in Types(assembly).Where(IsConcrete)) {
            if (type.FullName is not { } name || !sources.TryGetValue(name, out var source)) {
                continue;
            }
            if (BlockEntry(type, source) is { } entry) {
                yield return entry;
            }
        }
    }

    static BlockEntry? BlockEntry(Type type, Source source) {
        var file = Path.GetFullPath(source.File);
        try {
            return Base(type, BlockBase) is { } block
                ? new BlockEntry(Path.GetDirectoryName(file)!, EntryForm.Base, Name(block.GetGenericArguments()[0]), file)
                : null;
        } catch (Exception e) when (e is FileNotFoundException or FileLoadException or TypeLoadException) {
            return null;
        }
    }

    static IEnumerable<BlockEntry> MetadataEntries(Assembly assembly, Dictionary<string, Source> sources) {
        var values = Metadata(assembly);
        if (!values.TryGetValue(ArchitectureKey, out var architecture) || SourceFolder(sources.Values) is not { } common) {
            yield break;
        }
        var project = ProjectFolder(common);
        var folder = values.TryGetValue(RootKey, out var root) ? Path.GetFullPath(Path.Combine(project, root)) : project;
        var file = Directory.EnumerateFiles(project, "*.csproj").FirstOrDefault() ?? project;
        var type = TypeName.Parse(architecture);
        var entry = new BlockEntry(Path.TrimEndingDirectorySeparator(folder), EntryForm.Metadata, type, file);
        yield return type is null ? entry.Names(architecture, TypeName.NoAssembly) : entry;
    }

    static Dictionary<string, string> Metadata(Assembly assembly) {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var attribute in assembly.GetCustomAttributesData().Where(IsMetadata)) {
            if (attribute.ConstructorArguments is { Count: 2 } arguments
                && arguments[0].Value is string key && arguments[1].Value is string value) {
                values.TryAdd(key, value);
            }
        }
        return values;
    }

    static bool IsMetadata(CustomAttributeData attribute) {
        try {
            return attribute.AttributeType.FullName == MetadataAttribute;
        } catch (Exception e) when (e is FileNotFoundException or FileLoadException or TypeLoadException) {
            return false;
        }
    }

    static IEnumerable<Type> Types(Assembly assembly) {
        try {
            return assembly.GetTypes();
        } catch (ReflectionTypeLoadException e) {
            return e.Types.OfType<Type>();
        }
    }

    static bool IsConcrete(Type type) => type is { IsAbstract: false, IsInterface: false, ContainsGenericParameters: false };

    static IEnumerable<Type> Bases(Type type) {
        for (var b = type.BaseType; b is not null; b = b.BaseType) {
            yield return b;
        }
    }

    static IReadOnlyList<string> BaseNames(Type type) =>
        [.. Bases(type).Select(b => (b.IsGenericType ? b.GetGenericTypeDefinition() : b).FullName!)];

    static Type? Base(Type type, string name) {
        for (var b = type.BaseType; b is not null; b = b.BaseType) {
            var definition = b.IsGenericType ? b.GetGenericTypeDefinition() : b;
            if (definition.FullName == name) {
                return b;
            }
        }
        return null;
    }

    static BlockEntry OnDisk(BlockEntry entry) =>
        entry with { Folder = DiskPath.Of(entry.Folder), Source = DiskPath.Of(entry.Source) };

    static TypeName Name(Type type) => new(type.FullName!, type.Assembly.GetName().Name!);

    static string? CommonFolder(IReadOnlyList<string> files) {
        var folders = files.Select(file => Path.GetDirectoryName(file)!.Split(Path.DirectorySeparatorChar)).ToList();
        if (folders.Count == 0) {
            return null;
        }
        var common = Enumerable.Range(0, folders.Min(f => f.Length))
            .TakeWhile(i => folders.All(f => string.Equals(f[i], folders[0][i], PathText.Comparison)))
            .Count();
        var folder = string.Join(Path.DirectorySeparatorChar.ToString(), folders[0].Take(common));
        return common == 0 || IsRoot(folder) ? null : folder;
    }

    static bool IsRoot(string folder) {
        var withSeparator = folder + Path.DirectorySeparatorChar;
        return PathText.Equal(
            Path.TrimEndingDirectorySeparator(withSeparator),
            Path.TrimEndingDirectorySeparator(Path.GetPathRoot(withSeparator) ?? ""));
    }

    static string PackageFolder() => Path.GetFullPath(
        Environment.GetEnvironmentVariable("NUGET_PACKAGES") is { Length: > 0 } packages
            ? packages
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages"));

    static string ProjectFolder(string start) =>
        FolderWalk.FindFolder(start, HasProject) ?? start;

    DllRead? Read(string dll) {
        IReadOnlyList<string> references;
        try {
            references = References(dll);
        } catch (Exception e) when (e is BadImageFormatException or IOException or InvalidOperationException) {
            return null;
        }
        var name = Path.GetFileNameWithoutExtension(dll);
        var plain = new BinDll(dll, name, SharedAssemblies.Contains(name), references, [], [], [], projects.Contains(name));
        if (!options.Projects.TryGetValue(name, out var project)) {
            return new DllRead(WithDefinitions(plain), []);
        }
        try {
            var assembly = context.LoadFromAssemblyPath(dll);
            var types = project.Types;
            var sources = types.GroupBy(t => t.FullName).ToDictionary(g => g.Key, g => g.First().Source);
            var unloaded = new List<UnloadedType>();
            var apps = AppClasses(assembly, sources, unloaded);
            var definitions = DefinitionsOf(assembly, sources, unloaded).ToList();
            var entries = apps.Select(AppEntry).Concat(TypeEntries(assembly, sources))
                .Concat(definitions.Select(d => d.Entry).OfType<BlockEntry>())
                .Concat(MetadataEntries(assembly, sources)).Select(OnDisk).Select(Check).ToList();
            var read = plain with {
                Documents = project.Files,
                Types = types,
                AppClasses = apps,
                Definitions = [.. definitions.Select(d => d.Type)],
                Unloaded = unloaded,
            };
            return new DllRead(read, entries);
        } catch (Exception e) when (e is BadImageFormatException or FileLoadException or IOException
            or TypeLoadException or InvalidOperationException) {
            return new DllRead(plain, []);
        }
    }

    static IReadOnlyList<string> References(string dll) {
        using var image = new PEReader(File.OpenRead(dll));
        if (!image.HasMetadata) {
            throw new BadImageFormatException($"{dll} has no .NET metadata.");
        }
        var metadata = image.GetMetadataReader();
        return [.. metadata.AssemblyReferences.Select(r => metadata.GetString(metadata.GetAssemblyReference(r).Name))];
    }

    BinDll WithDefinitions(BinDll dll) {
        if (!dll.References.Any(r => r.StartsWith(UmpirePrefix, StringComparison.Ordinal))) {
            return dll;
        }
        try {
            var found = DefinitionsOf(context.LoadFromAssemblyPath(dll.Path), [], []).Select(d => d.Type);
            return dll with { Definitions = [.. found] };
        } catch (Exception e) when (e is BadImageFormatException or FileLoadException or IOException
            or TypeLoadException or InvalidOperationException) {
            return dll;
        }
    }

    sealed record ReadDefinition(DefinitionType Type, BlockEntry? Entry);

    sealed record DllRead(BinDll Dll, IReadOnlyList<BlockEntry> Entries);
}
