namespace Umpire.CheckModel;

public static class LocationCheck {
    public static void Run(Architecture app, IReadOnlyList<AppType> types, Report report) {
        foreach (var type in types) {
            if (type.PlaceProblem is { } problem) {
                Rules.Add(app, report, RuleCodes.WrongType, problem, type, app.Trust.IsSure(type));
            }
            if (type.SplitInstances.Count > 1) {
                Rules.Add(app, report, RuleCodes.SplitType, $"{type.Name.Name} has parts in {CountOf(type.SplitInstances)} instances: "
                    + $"{string.Join(" and ", type.SplitInstances.Select(NameOf))}. Move the parts to one instance.", type, app.Trust.IsSure(type));
            }
            if (type.IsUnmapped) {
                Rules.Add(app, report, RuleCodes.UnmappedType, $"{type.Name.Name} is in a folder that the definition does not have. "
                    + "Move it to a part, or add the folder in Define.", type, app.Trust.IsSure(type));
            } else if (app.PlacementOf(type) is { } placement && IsWrong(type, placement)) {
                Rules.Add(app, report, RuleCodes.WrongType, $"{type.Name.Name} is in {placement.Where}, but it is not "
                    + $"{string.Join(" or ", placement.Part.Types.Select(t => t.Name))}. Move it, or change its base type.", type, app.Trust.IsSure(type));
            }
        }
    }

    static string NameOf(string instance) => instance.Length == 0 ? "the block root" : instance;

    static string CountOf(IReadOnlyList<string> instances) => instances.Count == 2 ? "two" : $"{instances.Count}";

    static bool IsWrong(AppType type, Placement placement) => Rules.IsChecked(placement) && !placement.FollowsUser
        && placement.Part.Types.Count > 0 && !placement.Part.Types.Any(type.Is);
}
