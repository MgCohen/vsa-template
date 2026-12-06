namespace EngineCore.Tests;

using Facts.Domain.Shared.Dll;
using StateHelpers;
using Umpire.CheckModel;
using Finding = Operations.Domain.Shared.Finding;

sealed class CheckedApp {
    readonly Lazy<IReadOnlyList<Finding>> findings;

    public CheckedApp(StateBlock state, StateInput input, IReadOnlyList<DllFacts> facts, IReadOnlyList<Finding> setup) {
        State = state;
        Facts = facts;
        App = StateModel.Load(state.Files, input);
        var files = SourceTypes.Of(App.Model.Inputs.Facts).Local.ToDictionary(t => t.Ref, t => t.File);
        Types = [.. App.Model.Types.Select(t => new CheckedType(
            new TypeName(t.Ref.FullName, t.Ref.Assembly),
            files.GetValueOrDefault(t.Ref, ""),
            App.Model.Map.Of(t.Ref)))];
        var checks = ModelChecks.All;
        var report = new Lazy<Report>(() => StateCheck.Run(state.Files, input, checks));
        findings = new(() => [.. report.Value.Findings.Select(Model.Infrastructure.ModelFindings.Converted), .. setup]);
    }

    public StateBlock State { get; }

    public IReadOnlyList<DllFacts> Facts { get; }

    public CheckInput App { get; }

    public Map Map => App.Model.Map;

    public IReadOnlyList<CheckedType> Types { get; }

    public IReadOnlyList<CheckedType> Unmapped => [.. Types.Where(t => t.IsUnmapped)];

    public IReadOnlyList<Finding> Findings() => findings.Value;

    public CheckedType Type(string fullName) => Types.Single(t => t.Name.FullName == fullName);

    public CheckedType Named(string name) => Types.Single(t => t.Name.Name == name);

    public Instance? PlaceOf(string fullName) => Types.FirstOrDefault(t => t.Name.FullName == fullName)?.Instance;

    public TypeFacts FactsOf(string fullName) => App.Model.Inputs.Facts
        .SelectMany(f => f.ProjectFacts.Files).SelectMany(f => f.Types).First(t => t.Name.FullName == fullName);

    public DllType Fact(string fullName) => Facts.SelectMany(f => f.Types).First(t => t.Name.FullName == fullName);
}
