namespace Jobs.Domain;

using Operations.Domain.Shared;

// The content of a findings file. Blocks: the stamp of each checked block, by its full folder path.
public sealed record SavedFindings(IReadOnlyList<Finding> Findings, IReadOnlyDictionary<string, string> Blocks);
