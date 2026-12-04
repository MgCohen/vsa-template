namespace Umpire.CheckModel;

public sealed record SelectionEntry(int Concept, IReadOnlyList<IModifier> Modifiers, IReadOnlyList<IFilter> Filters);
