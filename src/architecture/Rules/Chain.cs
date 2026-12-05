namespace Umpire.Architecture;

public abstract class Chain<TSelf> where TSelf : Chain<TSelf> {
    internal readonly List<Entry> Entries = [];

    private protected virtual bool TakesOnlyDepth => true;

    public TSelf And<T>(UseTags tags = default) where T : Concept => Begin(typeof(T), tags);

    public TSelf Under<T>() where T : Concept => Filter(FilterKind.Under, typeof(T));

    public TSelf Outside<T>() where T : Concept => Filter(FilterKind.Outside, typeof(T));

    internal TSelf Begin(Type concept, UseTags tags) {
        if (TakesOnlyDepth && !tags.HasOnlyDepth) {
            throw new InvalidOperationException(
                $"Rules: {Concept.Display(concept)}({tags}) is not a use target, so it takes only a Depth. "
                + "Access and Boundary are tags of a target of Uses or Denies.");
        }
        Entries.Add(new Entry(concept, tags));
        return (TSelf)this;
    }

    internal TSelf Filter(FilterKind kind, Type concept) {
        foreach (var entry in Entries) {
            entry.Filters.Add(new Filter(kind, concept));
        }
        return (TSelf)this;
    }
}
