namespace Umpire.CheckModel;

public sealed record Inputs(Sources Sources, CheckConfig Config, DefinitionData Definition, IReadOnlyList<LoadedSnapshot> Facts);
