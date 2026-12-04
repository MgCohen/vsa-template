namespace StateHelpers;

using Umpire.CheckModel;
using Api = Umpire.Architecture;

public sealed class TypeChains : IConceptChains {
    readonly Dictionary<string, IReadOnlyList<string>> chains = new(StringComparer.Ordinal);

    public TypeChains(IEnumerable<Type> concepts) {
        foreach (var concept in concepts.Where(c => c.FullName is not null)) {
            chains[concept.FullName!] = [.. Bases(concept)];
        }
    }

    public static TypeChains Of(Api.ResolvedDefinition resolved) => new(resolved.Parts.Select(p => p.Concept!.GetType()));

    public IReadOnlyList<string>? BasesOf(TypeName concept) => chains.TryGetValue(concept.FullName, out var bases) ? bases : null;

    static IEnumerable<string> Bases(Type type) {
        for (var current = type; current is not null; current = current.BaseType) {
            yield return current.FullName ?? current.Name;
        }
    }
}
