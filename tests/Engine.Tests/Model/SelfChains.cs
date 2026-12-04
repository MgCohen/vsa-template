namespace CheckModel.Tests;

using Umpire.CheckModel;

sealed class SelfChains : IConceptChains {
    public IReadOnlyList<string>? BasesOf(TypeName concept) => [concept.FullName];
}
