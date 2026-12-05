namespace Umpire.CheckModel;

public interface ICountVerb : IVerb {
    IReadOnlyList<IModifier> Modifiers { get; }
    IReadOnlyList<ILimit> Limits { get; }
}
