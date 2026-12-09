namespace Umpire.CheckModel.Export;

using Umpire.Architecture;

public static class FactsBundle {
    public static IReadOnlyList<BundleFacts> Of(IReadOnlyList<BundleSources> bundles) {
        var owners = Owners(bundles);
        return [.. bundles.Select(bundle => new BundleFacts(bundle.Assembly, Merge(bundle, owners)))];
    }

    static Dictionary<TypeRef, string> Owners(IReadOnlyList<BundleSources> bundles) {
        var owners = new Dictionary<TypeRef, string>();
        foreach (var bundle in bundles) {
            var types = bundle.Projects.SelectMany(project => project.Types ?? []);
            foreach (var entry in types.Where(entry => entry.Local)) {
                owners[entry.Ref] = bundle.Assembly;
            }
        }
        return owners;
    }

    static FactsDocument Merge(BundleSources bundle, Dictionary<TypeRef, string> owners) {
        var projects = bundle.Projects;
        var locals = new Dictionary<TypeRef, FactsEntry>();
        var outside = new Dictionary<TypeRef, FactsEntry>();
        foreach (var entry in projects.SelectMany(project => project.Types ?? [])) {
            Add(Renamed(entry.Ref, owners), entry, bundle.Assembly, locals, outside);
        }
        var sources = Reached(locals, outside, owners);
        var entries = sources.Keys
            .OrderBy(key => key.FullName, StringComparer.Ordinal)
            .ThenBy(key => key.Assembly, StringComparer.Ordinal)
            .Select(key => sources[key] with { Ref = key, Relations = Relations(sources[key], owners) })
            .ToList();
        var noType = projects.SelectMany(project => project.FilesWithNoType ?? [])
            .Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal).ToList();
        return new FactsDocument(
            new FactsId(bundle.Assembly), ProjectFacts.CurrentFormat,
            notCompiled: [], filesWithNoType: noType, types: entries, references: References(bundle, owners));
    }

    static void Add(
        TypeRef key, FactsEntry entry, string bundle,
        Dictionary<TypeRef, FactsEntry> locals, Dictionary<TypeRef, FactsEntry> outside) {
        if (entry.Local && key.Assembly == bundle) {
            if (!locals.ContainsKey(key)) {
                locals[key] = entry;
            }
        } else if (!outside.TryGetValue(key, out var found) || found.Relations.Count < entry.Relations.Count) {
            outside[key] = entry with { Local = false };
        }
    }

    static Dictionary<TypeRef, FactsEntry> Reached(
        Dictionary<TypeRef, FactsEntry> locals, Dictionary<TypeRef, FactsEntry> outside, Dictionary<TypeRef, string> owners) {
        var sources = new Dictionary<TypeRef, FactsEntry>(locals);
        var next = new Queue<FactsEntry>(locals.Values);
        while (next.Count > 0) {
            var entry = next.Dequeue();
            foreach (var target in entry.Relations.SelectMany(r => r.Args.Concat([r.Target]))) {
                var key = Renamed(target, owners);
                if (!sources.ContainsKey(key) && outside.TryGetValue(key, out var found)) {
                    sources[key] = found;
                    next.Enqueue(found);
                }
            }
        }
        return sources;
    }

    static IReadOnlyList<Relation> Relations(FactsEntry entry, Dictionary<TypeRef, string> owners) =>
        FactsWriter.Sorted(entry.Relations.Select(relation => relation with {
            Target = Renamed(relation.Target, owners),
            Args = [.. relation.Args.Select(arg => Renamed(arg, owners))],
        }));

    static IReadOnlyList<string> References(BundleSources bundle, Dictionary<TypeRef, string> owners) {
        var bundles = owners.GroupBy(owner => owner.Key.Assembly, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Value, StringComparer.Ordinal);
        return [.. bundle.Projects.SelectMany(project => project.References ?? [])
            .Select(assembly => bundles.TryGetValue(assembly, out var owner) ? owner : assembly)
            .Where(assembly => assembly != bundle.Assembly)
            .Distinct(StringComparer.Ordinal).OrderBy(assembly => assembly, StringComparer.Ordinal)];
    }

    static TypeRef Renamed(TypeRef type, Dictionary<TypeRef, string> owners) =>
        owners.TryGetValue(type, out var owner) ? type with { Assembly = owner } : type;
}
