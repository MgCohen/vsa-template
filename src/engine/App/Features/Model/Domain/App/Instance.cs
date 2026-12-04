namespace Umpire.CheckModel;

public sealed record Instance(Part Part, IReadOnlyDictionary<string, string> Values, string Path);
