namespace Umpire.Architecture;

public sealed class PartOptions {
    public static PartOptions BuiltIn => new() {
        DefaultPermission = Permission.Deny,
        Boundary = Umpire.Architecture.Boundary.Open,
        SameConcept = Umpire.Architecture.SameConcept.Ignores,
        Depth = Umpire.Architecture.Depth.WithChildren,
        Access = Umpire.Architecture.Access.Public,
        Presence = Umpire.Architecture.Presence.Optional,
    };

    public Permission? DefaultPermission { get; set; }
    public Boundary? Boundary { get; set; }
    public SameConcept? SameConcept { get; set; }
    public Depth? Depth { get; set; }
    public Access? Access { get; set; }
    public Presence? Presence { get; set; }

    internal static PartOptions From(Action<PartOptions> configure) {
        var options = new PartOptions();
        configure(options);
        return options;
    }

    internal PartOptions Over(PartOptions fallback) => new() {
        DefaultPermission = DefaultPermission ?? fallback.DefaultPermission,
        Boundary = Boundary ?? fallback.Boundary,
        SameConcept = SameConcept ?? fallback.SameConcept,
        Depth = Depth ?? fallback.Depth,
        Access = Access ?? fallback.Access,
        Presence = Presence ?? fallback.Presence,
    };
}
