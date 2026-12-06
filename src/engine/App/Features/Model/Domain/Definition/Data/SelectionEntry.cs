namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record SelectionEntry(int Concept, IReadOnlyTagSet<Tag> Tags, IReadOnlyList<IFilter> Filters);
