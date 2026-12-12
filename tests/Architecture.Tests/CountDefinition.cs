namespace EngineCore.Tests;

using Umpire.Architecture;

public interface ICounted;

public interface ISmallCounted;

public interface ITagged;

public interface INeeded;

public record Box : Concept {
    public override string Folder => "Boxes";
}

public record Item : Concept {
    public override IReadOnlyList<Type> OfTypes => [typeof(ICounted)];

    public record Small : Concept {
        public override IReadOnlyList<Type> OfTypes => [typeof(ISmallCounted)];
    }
}

public abstract record Piece : Concept;

public record Shelf : Concept {
    public record Pieces : Piece {
        public override IReadOnlyList<Type> OfTypes => [typeof(ICounted)];
    }
}

public record Tag : Concept {
    public override IReadOnlyList<Type> OfTypes => [typeof(ITagged)];
}

public record NeededByConcept : Concept {
    protected override void Configure(PartOptions defaults) {
        defaults.Presence = Presence.Required;
    }

    public override IReadOnlyList<Type> OfTypes => [typeof(INeeded)];
}

public sealed class CountDefinition(Action<RuleBook>? rules = null, Action<IPartChain>? parts = null, bool? required = null)
    : Definition {
    public const string BlockFolder = "C:/count-app/App";
    public const string OutsideFolder = "C:/count-app/Other";

    public IReadOnlyList<ContentResult> Names(params SourceType[] types) {
        var resolved = new ResolvedDefinition(this);
        return resolved.Names(resolved.Place(types, BlockFolder));
    }

    public IReadOnlyList<ContentResult> Traits(params SourceType[] types) {
        var resolved = new ResolvedDefinition(this);
        return resolved.Traits(resolved.Place(types, BlockFolder));
    }

    public static SourceType Fact(string name, string box, Type? baseType = null, params string[] arguments) {
        var type = TestTypes.Of($"App.{box}.{name}", "App", $"{BlockFolder}/Boxes/{box}/{name}.cs");
        return baseType is null
            ? type
            : type.Linked(baseType.IsInterface ? RelationKind.Implements : RelationKind.Base, baseType.FullName!, arguments);
    }

    protected override void Configure(DefinitionConfig config) {
        config.Defaults.Presence = required is { } value ? value ? Presence.Required : Presence.Optional : null;
    }

    protected override void Define(Part block, Part kernel) {
        var box = block.AddGroup<Box>();
        if (parts is null) {
            box.Add<Item>().And<Item.Small>().And<Tag>().InParentFolder();
        } else {
            parts(box);
        }
    }

    protected override void Rules(RuleBook book) => rules?.Invoke(book);
}
