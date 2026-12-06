namespace Umpire.CheckModel;

using Umpire.Architecture;
using Api = Umpire.Architecture;

public static class OptionTags {
    public static TagSetOptions<Tag> Keys { get; } = new TagSetOptions<Tag>()
        .One<Api.Permission>().One<Api.Boundary>().One<Api.SameConcept>()
        .One<Api.Depth>().One<Api.Access>().One<Api.Presence>();

    public static IReadOnlyTagSet<Tag> Set(params IEnumerable<Tag?>[] groups) {
        var tags = new TagSet<Tag>();
        foreach (var tag in groups.SelectMany(group => group).OfType<Tag>()) {
            tags.Add(tag);
        }
        return tags;
    }

    public static IEnumerable<Tag?> Of(Api.PartOptions options) =>
        [
            options.DefaultPermission, options.Boundary, options.SameConcept,
            options.Depth, options.Access, options.Presence,
        ];

    public static IEnumerable<Tag?> Of(Api.Depth? depth, Api.Access? access, Api.Boundary? boundary) =>
        [depth, access, boundary];

    public static Api.PartOptions Read(IReadOnlyTagSet<Tag> tags) => new() {
        DefaultPermission = tags.Find<Api.Permission>(),
        Boundary = tags.Find<Api.Boundary>(),
        SameConcept = tags.Find<Api.SameConcept>(),
        Depth = tags.Find<Api.Depth>(),
        Access = tags.Find<Api.Access>(),
        Presence = tags.Find<Api.Presence>(),
    };
}
