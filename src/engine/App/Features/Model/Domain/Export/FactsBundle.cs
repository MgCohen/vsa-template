namespace Umpire.CheckModel.Export;

public static class FactsBundle {
    static readonly List<string> order = [.. FactsRelation.Order];

    public static IReadOnlyList<BundleFacts> Of(IReadOnlyList<BundleSources> bundles) {
        var owners = Owners(bundles);
        return [.. bundles.Select(bundle => new BundleFacts(bundle.Assembly, Merge(bundle, owners)))];
    }

    static Dictionary<TypeKey, string> Owners(IReadOnlyList<BundleSources> bundles) {
        var owners = new Dictionary<TypeKey, string>();
        foreach (var bundle in bundles) {
            var types = bundle.Projects.SelectMany(project => project.Types ?? []);
            foreach (var entry in types.Where(entry => entry.Local)) {
                owners[new TypeKey(entry.Name, entry.Assembly)] = bundle.Assembly;
            }
        }
        return owners;
    }

    static FactsDocument Merge(BundleSources bundle, Dictionary<TypeKey, string> owners) {
        var projects = bundle.Projects;
        var locals = new Dictionary<TypeKey, LocalSource>();
        var outside = new Dictionary<TypeKey, LocalSource>();
        foreach (var project in projects) {
            var types = project.Types ?? [];
            foreach (var entry in types) {
                Add(new LocalSource(Renamed(entry, owners), entry, types), bundle.Assembly, locals, outside);
            }
        }
        var sources = Reached(locals, outside, owners);
        var keys = sources.Keys
            .OrderBy(key => key.Name, StringComparer.Ordinal)
            .ThenBy(key => key.Assembly, StringComparer.Ordinal)
            .ToList();
        var index = new Dictionary<TypeKey, int>();
        foreach (var key in keys) {
            index[key] = index.Count;
        }
        var entries = keys.Select(key => sources[key].Entry with {
            Assembly = key.Assembly,
            Relations = Relations(sources[key], index, owners),
        }).ToList();
        var noType = projects.SelectMany(project => project.FilesWithNoType ?? [])
            .Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal).ToList();
        return new FactsDocument(
            ProjectFacts.CurrentFormat, FilesWithNoType: noType.Count == 0 ? null : noType, Types: entries);
    }

    static void Add(
        LocalSource source, string bundle,
        Dictionary<TypeKey, LocalSource> locals, Dictionary<TypeKey, LocalSource> outside) {
        if (source.Entry.Local && source.Key.Assembly == bundle) {
            if (!locals.ContainsKey(source.Key)) {
                locals[source.Key] = source;
            }
        } else if (!outside.TryGetValue(source.Key, out var found)
            || found.Entry.Relations.Count < source.Entry.Relations.Count) {
            outside[source.Key] = source with { Entry = source.Entry with { Local = false } };
        }
    }

    static Dictionary<TypeKey, LocalSource> Reached(
        Dictionary<TypeKey, LocalSource> locals, Dictionary<TypeKey, LocalSource> outside,
        Dictionary<TypeKey, string> owners) {
        var sources = new Dictionary<TypeKey, LocalSource>(locals);
        var next = new Queue<LocalSource>(locals.Values);
        while (next.Count > 0) {
            var source = next.Dequeue();
            foreach (var target in source.Entry.Relations.SelectMany(r => r.Args.Concat([r.Target]))) {
                var key = Renamed(source.Types[target], owners);
                if (!sources.ContainsKey(key) && outside.TryGetValue(key, out var found)) {
                    sources[key] = found;
                    next.Enqueue(found);
                }
            }
        }
        return sources;
    }

    static IReadOnlyList<FactsRelation> Relations(
        LocalSource source, Dictionary<TypeKey, int> index, Dictionary<TypeKey, string> owners) =>
        [.. source.Entry.Relations
            .Select(relation => relation with {
                Target = index[Renamed(source.Types[relation.Target], owners)],
                Args = [.. relation.Args.Select(arg => index[Renamed(source.Types[arg], owners)])],
            })
            .OrderBy(relation => order.IndexOf(relation.Type)).ThenBy(relation => relation.Target)
            .ThenBy(relation => relation.Access, StringComparer.Ordinal)
            .ThenBy(relation => relation.Member, StringComparer.Ordinal)
            .ThenBy(relation => string.Join(",", relation.Args), StringComparer.Ordinal)];

    static string? Owner(FactsEntry entry, Dictionary<TypeKey, string> owners) =>
        owners.TryGetValue(new TypeKey(entry.Name, entry.Assembly), out var owner) ? owner : null;

    static TypeKey Renamed(FactsEntry entry, Dictionary<TypeKey, string> owners) =>
        new(entry.Name, Owner(entry, owners) ?? entry.Assembly);

    sealed record TypeKey(string Name, string Assembly);

    sealed record LocalSource(TypeKey Key, FactsEntry Entry, IReadOnlyList<FactsEntry> Types);
}
