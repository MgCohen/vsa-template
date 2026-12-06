namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record SelectionEntry(int Concept, IReadOnlyTagSet<DataTag> Tags, IReadOnlyList<IFilter> Filters);
