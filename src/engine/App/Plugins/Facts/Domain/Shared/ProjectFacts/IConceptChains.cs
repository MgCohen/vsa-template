namespace Umpire.CheckModel;

public interface IConceptChains {
    IReadOnlyList<string>? BasesOf(TypeName concept);
}
