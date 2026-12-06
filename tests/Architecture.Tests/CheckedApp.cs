namespace EngineCore.Tests;

using Facts.Domain.Shared.Dll;
using Model.Slices.CheckBlock;
using StateHelpers;
using Umpire.CheckModel;
using Finding = Operations.Domain.Shared.Finding;

sealed class CheckedApp {
    readonly Lazy<IReadOnlyList<Finding>> findings;
    readonly Lazy<Umpire.CheckModel.Arch.Architecture> arch;

    public CheckedApp(StateBlock state, StateInput input, IReadOnlyList<DllFacts> facts, IReadOnlyList<Finding> setup) {
        State = state;
        Facts = facts;
        Architecture = StateModel.Load(state.Files, input);
        arch = new(() => StateModel.LoadArch(state.Files, input));
        var checks = ModelChecks.All;
        var report = new Lazy<Report>(() => StateCheck.Run(state.Files, input, checks));
        findings = new(() => [.. report.Value.Findings.Select(Model.Infrastructure.ModelFindings.Converted), .. setup]);
    }

    public StateBlock State { get; }

    public IReadOnlyList<DllFacts> Facts { get; }

    public Architecture Architecture { get; }

    public Umpire.CheckModel.Arch.Architecture Arch => arch.Value;

    public IReadOnlyList<AppType> Types => Architecture.Types;

    public IReadOnlyList<AppType> Unmapped => [.. Architecture.Types.Where(t => t.IsUnmapped)];

    public IReadOnlyList<Finding> Findings() => findings.Value;

    public AppType Type(string fullName) => Architecture.Types.Single(t => t.Name.FullName == fullName);

    public AppType Named(string name) => Architecture.Types.Single(t => t.Name.Name == name);

    public Placement? PlaceOf(string fullName) =>
        Architecture.Find(new TypeName(fullName, "")) is { } type
            ? Architecture.PlacementOf(type)
            : Architecture.Types.SelectMany(t => t.References).Select(r => r.Fact.Target).FirstOrDefault(n => n.FullName == fullName) is { } used
                ? Architecture.TargetOf(used)?.Placement
                : null;

    public DllType Fact(string fullName) => Facts.SelectMany(f => f.Types).First(t => t.Name.FullName == fullName);
}
