namespace Umpire.CheckModel.Export;

public sealed record BundleSources(string Assembly, IReadOnlyList<FactsDocument> Projects);
