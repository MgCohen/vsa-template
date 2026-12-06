namespace Umpire.CheckModel.Arch;

using Umpire.Architecture;
using Old = Umpire.CheckModel.Architecture;
using Trait = Umpire.CheckModel.Trait;

public sealed class AreCheck : ArchCheck {
    static readonly Code wrongTrait = new(RuleCodes.WrongTrait, "A type does not have the trait of an are rule");

    public override IReadOnlyList<Code> Codes => [wrongTrait];

    public override void Check(Old app, Report report) {
        foreach (var type in app.Slim.Model.Types) {
            Check(app.Slim, type, report);
        }
    }

    protected override void Check(TypeName name, Old app, Report report) {
        if (app.Slim.Model.Find(new TypeRef(name.FullName, name.Assembly)) is { } type) {
            Check(app.Slim, type, report);
        }
    }

    static void Check(CheckInput input, ArchType type, Report report) {
        var model = input.Model;
        if (model.Map.Of(type.Ref) is not { } instance || model.Map.FollowsUser(type.Ref)
            || instance.Part.IsExternal || instance.Part.IsBlockPlace) {
            return;
        }
        var data = model.Inputs.Definition;
        var isNested = type.Ref.FullName.Contains('+', StringComparison.Ordinal);
        foreach (var rule in data.Rules) {
            if (rule.Verb is not AreVerb { Trait: TraitTag tag } || !Covers(data, rule.Selection, instance.Part)) {
                continue;
            }
            var trait = tag.ToTrait();
            var fit = new TraitFit(type.Tags);
            if (isNested && !trait.ReadsNestedTypes || fit.Has(trait)) {
                continue;
            }
            var file = instance.Files[0];
            var position = input.Files.Find(file, type.Ref.Name.Split('`')[0], 0, true) ?? SourcePosition.None;
            report.Add(
                wrongTrait.Id,
                $"{type.Ref.Name} is in {instance.Where}, but {fit.Miss(trait)}, so it breaks the rule "
                + $"\"{Text(data, rule.Selection)} types are {trait}\". Change the type, or move it to another part.",
                file,
                position.Line,
                position.Column,
                input.Trust.IsSure(type.Ref),
                new TypeName(type.Ref.FullName, type.Ref.Assembly));
        }
    }

    static bool Covers(DefinitionData data, Selection selection, Part part) => selection.Entries.Any(entry =>
        part.Is(data.Types[entry.Concept].Name)
        && selection.Filters.Concat(entry.Filters).All(f => part.IsUnder(data.Types[f.Concept].Name)));

    static string Text(DefinitionData data, Selection selection) =>
        string.Join(" and ", selection.Entries.Select(entry => Text(data, selection, entry)));

    static string Text(DefinitionData data, Selection selection, SelectionEntry entry) {
        var concept = data.Types[entry.Concept].TypeName.Display;
        var options = ModifierOptions.Read(entry.Modifiers);
        var named = new object?[] { options.Access, options.Depth, options.Boundary }.OfType<object>().ToList();
        var filters = selection.Filters.Concat(entry.Filters)
            .Select(f => $"{FilterWord(f)}<{data.Types[f.Concept].TypeName.Display}>");
        var head = named.Count == 0 ? concept : $"{concept}({string.Join(", ", named)})";
        return string.Join(" ", new[] { head }.Concat(filters));
    }

    static string FilterWord(IFilter filter) => filter is InFilter pair ? pair.IsOther ? "InOther" : "InSame" : "Under";

    sealed class TraitFit(IReadOnlyTagSet<TypeTag> tags) {
        IReadOnlyList<string> Mutable => tags.Find<TypeTag.Mutable>()?.Members ?? [];

        public bool Has(Trait trait) => trait.Kind switch {
            TraitKind.Static => tags.Has<TypeTag.Static>(),
            TraitKind.Abstract => tags.Has<TypeTag.Abstract>() && tags.Has(TypeTag.Kind.Class),
            TraitKind.Sealed => tags.Has<TypeTag.Sealed>() && tags.Has(TypeTag.Kind.Class),
            TraitKind.Record => tags.Has<TypeTag.Record>(),
            TraitKind.Struct => tags.Has(TypeTag.Kind.Struct),
            TraitKind.Interface => tags.Has(TypeTag.Kind.Interface),
            TraitKind.Enum => tags.Has(TypeTag.Kind.Enum),
            TraitKind.Delegate => tags.Has(TypeTag.Kind.Delegate),
            TraitKind.Immutable => Mutable.Count == 0,
            TraitKind.AnyOf => trait.Of.Any(Has),
            TraitKind.AllOf => trait.Of.All(Has),
            TraitKind.Not => !Has(trait.Of[0]),
            _ => throw new InvalidOperationException($"The trait {trait.Kind} has no check. Add it to AreCheck."),
        };

        public string Miss(Trait trait) => trait.Kind switch {
            TraitKind.AllOf => Miss(trait.Of.First(t => !Has(t))),
            TraitKind.Immutable => $"it is not immutable ({string.Join(", ", Mutable)} can change)",
            TraitKind.Not => $"it is {trait.Of[0].Text}",
            _ => $"it is not {trait.Text}",
        };
    }
}
