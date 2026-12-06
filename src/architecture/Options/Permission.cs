namespace Umpire.Architecture;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The name of the rule option.")]
public abstract record Permission : PartOption {
    public static Permission Allow { get; } = new AllowValue();

    public static Permission Deny { get; } = new DenyValue();

    sealed record AllowValue : Permission {
        public override string ToString() => nameof(Allow);
    }

    sealed record DenyValue : Permission {
        public override string ToString() => nameof(Deny);
    }
}
