namespace Umpire.Architecture;

public sealed class TraitRule {
    internal TraitRule(IReadOnlyList<Entry> subjects, Trait trait) {
        Subjects = subjects;
        Trait = trait;
    }

    internal IReadOnlyList<Entry> Subjects { get; }
    internal Trait Trait { get; private set; }

    public TraitRule And<T>() where T : Trait, new() {
        Trait &= new T();
        return this;
    }

    public override string ToString() => $"{string.Join(" and ", Subjects)} types are {Trait}";
}
