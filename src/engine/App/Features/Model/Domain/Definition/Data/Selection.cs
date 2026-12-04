namespace Umpire.CheckModel;

public sealed record Selection(IReadOnlyList<SelectionEntry> Entries, IReadOnlyList<IFilter> Filters);
