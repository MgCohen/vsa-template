namespace Umpire.Architecture;

internal sealed class PartGroup : IPartChain {
    readonly List<Part> parts;
    readonly bool overlay;

    internal PartGroup(IEnumerable<Part> parts, bool overlay = false) {
        this.parts = [.. parts];
        this.overlay = overlay;
    }

    public IPartChain Add<T>() where T : Concept, new() =>
        new PartGroup(parts.Select(p => In(p, part => part.Add<T>())), overlay);

    public IPartChain AddGroup<T>(string? folder = null) where T : Concept, new() =>
        new PartGroup(parts.Select(p => In(p, part => part.Group<T>(folder, null))), overlay);

    public IPartChain AddGroup<T>(Boundary boundary, string? folder = null) where T : Concept, new() =>
        new PartGroup(parts.Select(p => In(p, part => part.Group<T>(folder, boundary))), overlay);

    public IPartChain And<T>() where T : Concept, new() {
        var parents = parts.Select(p => p.Parent ?? throw new InvalidOperationException("The block has no sibling.")).Distinct();
        return new PartGroup(parts.Concat(parents.Select(p => In(p, part => part.Add<T>()))), overlay);
    }

    Part In(Part parent, Func<Part, Part> add) => overlay ? parent.Overlay(add) : add(parent);

    public IPartChain InParentFolder() {
        foreach (var part in parts) {
            part.InParentFolder();
        }
        return this;
    }

    public IPartChain OfType<T>(bool? required = null) => OfType(typeof(T), required);

    public IPartChain OfType(Type type, bool? required = null) {
        foreach (var part in parts) {
            part.OfType(type, required);
        }
        return this;
    }

    public IPartChain Takes<T>() where T : Concept => Each(part => part.Takes<T>());

    public IPartChain TakenBy<T>() => Each(part => part.TakenBy<T>());

    public IPartChain InSame<T>() where T : Concept => Each(part => part.InSame<T>());

    public IPartChain NameStartsWith(string text) => Each(part => part.NameStartsWith(text));

    public IPartChain NameEndsWith(string text) => Each(part => part.NameEndsWith(text));

    public IPartChain NamedAfterGroup(string suffix = "") => Each(part => part.NamedAfterGroup(suffix));

    public IPartChain NamedAfterGroup<T>(string suffix = "") where T : Concept => Each(part => part.NamedAfterGroup<T>(suffix));

    IPartChain Each(Action<Part> name) {
        foreach (var part in parts) {
            name(part);
        }
        return this;
    }
}
