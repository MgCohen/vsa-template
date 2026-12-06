namespace Umpire.CheckModel;

sealed record Bound(Part Part, IReadOnlyDictionary<string, string> Values, bool FollowsUser = false) {
    public static readonly IReadOnlyDictionary<string, string> NoValues = new Dictionary<string, string>();

    public string Path =>
        Values.Aggregate(Part.Path, (path, value) => path.Replace($"{{{value.Key.ToLowerInvariant()}}}", value.Value));

    public Bound Follow(Part user) => new(user, Values, FollowsUser: true);
}
