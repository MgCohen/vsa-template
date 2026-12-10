namespace Umpire.Architecture;

public abstract class ArchitectureTest<TDefinition> where TDefinition : Definition, new() {
    static readonly string BlockFolder =
        System.IO.Path.GetFullPath(System.IO.Path.DirectorySeparatorChar + "umpire-block");

    ResolvedDefinition? resolved;

    protected TDefinition Definition => (TDefinition)Resolved.Definition;

    ResolvedDefinition Resolved => resolved ??= new ResolvedDefinition(new TDefinition());

    protected Place At<T>(string folder, params Type[] neighbors) => At(typeof(T), folder, neighbors);

    protected Place At(Type type, string folder, params Type[] neighbors) {
        var placed = new[] { type }.Concat(neighbors).Distinct().ToList();
        var types = placed.Select(t => ArchTypeOf.InOwnFile(t, FileIn(folder, t.Name))).ToList();
        if (types.GroupBy(t => t.Ref).FirstOrDefault(same => same.Count() > 1) is { } twice) {
            throw new ArgumentException(
                $"At gets two types with the name {twice.Key.FullName}. A closed generic type has the name of its open type, so give it one time.");
        }
        var lineage = new Lineage(types.Select(t => t.Type).Concat(placed.SelectMany(ArchTypeOf.Chain)));
        var bindings = Resolved.Place(types, lineage, BlockFolder, InnerBlocks(folder), []);
        return new Place(folder, bindings.Of(types[0].Ref.FullName)) { Placed = bindings };
    }

    protected Place At(string folder) {
        var type = ArchTypeOf.Plain("PlainType", FileIn(folder, "PlainType"));
        return new Place(folder, Resolved.Place([type], BlockFolder, InnerBlocks(folder)).All.SingleOrDefault());
    }

    protected Decision MayUse(Place from, Place to) {
        var user = from.Binding ?? throw NotMapped(from);
        var target = to.Binding ?? throw NotMapped(to);
        return Resolved.DecisionFor(user, target);
    }

    protected IReadOnlyList<string> Problems(Place place) {
        var binding = place.Binding ?? throw NotMapped(place);
        var bindings = place.Placed!;
        return [.. Resolved.Names(bindings).Concat(Resolved.Traits(bindings)).Concat(Resolved.Places(bindings))
            .Where(result => result.At == binding)
            .Select(result => result.Message)];
    }

    static string FileIn(string folder, string name) =>
        System.IO.Path.Combine(BlockFolder, string.Join("/", Segments(folder)), name + ".cs");

    static string[] Segments(string folder) =>
        folder.Replace('\\', '/').Split(['/'], StringSplitOptions.RemoveEmptyEntries);

    static bool Covers(string[] pattern, string[] segments) =>
        pattern.Length <= segments.Length
        && pattern.Select((segment, i) => Fits(segment, segments[i])).All(fits => fits);

    static bool Fits(string pattern, string folder) =>
        pattern.StartsWith("{", StringComparison.Ordinal)
        || string.Equals(pattern, folder, StringComparison.OrdinalIgnoreCase);

    static InvalidOperationException NotMapped(Place place) =>
        new($"No part takes a type in {place.Folder}. Use a folder of the definition, or assert IsMapped.");

    IReadOnlyList<string> InnerBlocks(string folder) {
        var segments = Segments(folder);
        return [.. Resolved.Parts
            .Where(p => p.IsBlockPlace && !p.IsExternal && (p.HasFolder || p.IsGroup))
            .Select(p => p.Path.Split('/'))
            .Where(pattern => Covers(pattern, segments))
            .Select(pattern => System.IO.Path.Combine(BlockFolder, string.Join("/", segments.Take(pattern.Length))))];
    }
}
