namespace Model.Infrastructure;

using Facts.Domain.Shared.Compile;
using Facts.Infrastructure;
using Operations.Domain.Shared;
using Umpire.CheckModel;

public sealed record CompileLoad(
    CompileProject Project,
    FactsTarget? Target,
    IReadOnlyList<Finding> Notices,
    bool CanSave = false,
    CompileLoad.LoadedApp? Loaded = null) {
    public sealed record LoadedApp(
        string Block, IModelFacts Facts, CheckInput App, IReadOnlyList<string>? NotCompiled);
}
