namespace Umpire.Architecture;

public abstract record Presence : PartOption {
    public static Presence Required { get; } = new RequiredValue();

    public static Presence Optional { get; } = new OptionalValue();

    sealed record RequiredValue : Presence {
        public override string ToString() => nameof(Required);
    }

    sealed record OptionalValue : Presence {
        public override string ToString() => nameof(Optional);
    }
}
