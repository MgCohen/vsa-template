namespace Umpire.CheckModel;

public sealed record CurrentProject(ProjectFacts ProjectFacts, Func<TypeName, IReadOnlyList<AppReference>> References);
