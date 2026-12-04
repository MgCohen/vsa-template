namespace Model.Infrastructure;

using Facts.Infrastructure;
using Umpire.CheckModel;

sealed class CompileChains(Func<IModelFacts> facts) : IConceptChains {
    public IReadOnlyList<string>? BasesOf(TypeName concept) => facts().BasesOf(concept.FullName);
}
