namespace Umpire.CheckModel;

public sealed record TypeRequired(string Type, int Of) : IModifier {
    public const string Required = "requiredType";
    public const string NotRequired = "notRequiredType";

    public static readonly IReadOnlyList<string> Words = [Required, NotRequired];

    public bool IsRequired => Type == Required;
}
