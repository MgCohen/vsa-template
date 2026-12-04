namespace Umpire.CheckModel;

public sealed record FactsRelation(string Type, int Target, IReadOnlyList<int> Args, string? Access = null, string? Member = null) {
    public const string Base = "base";
    public const string Implements = "implements";
    public const string Use = "use";
    public const string Expose = "expose";
    public const string Attribute = "attribute";
    public const string MemberAttribute = "member-attribute";
    public const string Public = "public";
    public const string Internal = "internal";

    public static readonly IReadOnlyList<string> Order = [Base, Implements, Expose, Attribute, MemberAttribute, Use];
}
