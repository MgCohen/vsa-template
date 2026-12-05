namespace Umpire.CheckModel;

using Api = Umpire.Architecture;

public static class ModifierOptions {
    public static IReadOnlyList<IModifier> Of(Api.PartOptions options) => [.. Words(options).OfType<string>().Select(w => new Modifier(w))];

    public static IReadOnlyList<IModifier> Of(Api.Depth? depth, Api.Access? access, Api.Boundary? boundary) =>
        Of(new Api.PartOptions { Depth = depth, Access = access, Boundary = boundary });

    public static IReadOnlyList<IModifier> Of(Api.UseTags tags) => [
        .. tags.Boundaries.SelectMany(boundary => Of(null, null, boundary)),
        .. tags.Depths.SelectMany(depth => Of(depth, null, null)),
        .. tags.Accesses.SelectMany(access => Of(null, access, null))];

    public static Api.PartOptions Read(IEnumerable<IModifier> modifiers) {
        var options = new Api.PartOptions();
        foreach (var word in modifiers.OfType<Modifier>().Select(m => m.Type)) {
            Set(options, word);
        }
        return options;
    }

    static IEnumerable<string?> Words(Api.PartOptions options) {
        yield return options.DefaultPermission is { } permission ? permission == Api.Permission.Allow ? Modifier.Allow : Modifier.Deny : null;
        yield return options.Boundary is { } boundary ? boundary == Api.Boundary.Open ? Modifier.Open : Modifier.Closed : null;
        yield return options.UseSameConcept is { } same ? same ? Modifier.SameConcept : Modifier.NoSameConcept : null;
        yield return options.Depth is { } depth ? depth == Api.Depth.Self ? Modifier.Self : Modifier.WithChildren : null;
        yield return options.Access is { } access ? access == Api.Access.Internal ? Modifier.Internal : Modifier.Public : null;
        yield return options.Required is { } required ? required ? Modifier.Required : Modifier.NotRequired : null;
    }

    static void Set(Api.PartOptions options, string word) {
        switch (word) {
            case Modifier.Allow or Modifier.Deny:
                options.DefaultPermission = word == Modifier.Allow ? Api.Permission.Allow : Api.Permission.Deny;
                break;
            case Modifier.Open or Modifier.Closed:
                options.Boundary = word == Modifier.Open ? Api.Boundary.Open : Api.Boundary.Closed;
                break;
            case Modifier.SameConcept or Modifier.NoSameConcept:
                options.UseSameConcept = word == Modifier.SameConcept;
                break;
            case Modifier.Self or Modifier.WithChildren:
                options.Depth = word == Modifier.Self ? Api.Depth.Self : Api.Depth.WithChildren;
                break;
            case Modifier.Internal or Modifier.Public:
                options.Access = word == Modifier.Internal ? Api.Access.Internal : Api.Access.Public;
                break;
            case Modifier.Required or Modifier.NotRequired:
                options.Required = word == Modifier.Required;
                break;
        }
    }
}
