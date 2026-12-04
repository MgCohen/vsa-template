namespace CheckModel.Tests;

using Umpire.CheckModel;

sealed class NoChains : IConceptChains {
    public IReadOnlyList<string>? BasesOf(TypeName concept) => null;
}
