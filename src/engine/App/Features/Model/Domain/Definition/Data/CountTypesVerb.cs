namespace Umpire.CheckModel;

public sealed record CountTypesVerb(string Type, int Of, IReadOnlyList<IModifier> Modifiers, IReadOnlyList<ILimit> Limits) : ICountVerb {
    public const string CountTypes = "countTypes";

    public static readonly IReadOnlyList<string> Words = [CountTypes];
}
