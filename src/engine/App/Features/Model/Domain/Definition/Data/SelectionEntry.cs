namespace Umpire.CheckModel;

public sealed record SelectionEntry(int Type, IReadOnlyList<IModifier> Modifiers, IReadOnlyList<IFilter> Filters);
