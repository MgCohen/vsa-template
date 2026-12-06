namespace Umpire.Architecture;

public abstract record SameConcept : PartOption {
    public static SameConcept Uses { get; } = new UsesValue();

    public static SameConcept Ignores { get; } = new IgnoresValue();

    sealed record UsesValue : SameConcept {
        public override string ToString() => nameof(Uses);
    }

    sealed record IgnoresValue : SameConcept {
        public override string ToString() => nameof(Ignores);
    }
}
