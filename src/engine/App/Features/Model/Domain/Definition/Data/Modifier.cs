namespace Umpire.CheckModel;

public sealed record Modifier(string Type) : IModifier {
    public const string Allow = "allow";
    public const string Deny = "deny";
    public const string Open = "open";
    public const string Closed = "closed";
    public const string SameConcept = "sameConcept";
    public const string NoSameConcept = "noSameConcept";
    public const string Self = "self";
    public const string WithChildren = "withChildren";
    public const string Internal = "internal";
    public const string Public = "public";
    public const string Required = "required";
    public const string NotRequired = "notRequired";
    public const string Other = "other";
    public const string Not = "not";
    public const string Reverse = "reverse";
    public const string OneKind = "oneKind";

    public static readonly IReadOnlyList<string> Words = [
        Allow, Deny, Open, Closed, SameConcept, NoSameConcept, Self, WithChildren, Internal, Public, Required, NotRequired,
        Other, Not, Reverse, OneKind,
    ];
}
