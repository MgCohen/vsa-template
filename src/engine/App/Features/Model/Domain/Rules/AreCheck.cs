namespace Umpire.CheckModel;

public sealed class AreCheck : ArchCheck {
    static readonly Code wrongTrait = new(RuleCodes.WrongTrait, "A type does not have the trait of an are rule");

    public override IReadOnlyList<Code> Codes => [wrongTrait];

    protected override void Check(AppType type, Architecture app, Report report) {
        if (app.PlacementOf(type) is not { FollowsUser: false } placement || !Rules.IsChecked(placement)) {
            return;
        }
        foreach (var rule in app.Definition.Traits.Where(r => r.Parts.Contains(placement.Part.Position)
            && (!type.IsNested || r.Condition.ReadsNestedTypes))) {
            var fit = new TraitFit(type.Content);
            if (!fit.Has(rule.Condition)) {
                Rules.Add(app, report, wrongTrait.Id,
                    $"{type.Name.Name} is in {placement.Where}, but {fit.Miss(rule.Condition)}, so it breaks the rule "
                    + $"\"{rule}\". Change the type, or move it to another part.", type, app.Trust.IsSure(type));
            }
        }
    }

    sealed class TraitFit(TypeContent type) {
        public bool Has(Trait trait) => trait.Kind switch {
            TraitKind.Static => type.IsStatic,
            TraitKind.Abstract => type.IsAbstract && type.Kind == TypeKind.Class,
            TraitKind.Sealed => type.IsSealed && type.Kind == TypeKind.Class,
            TraitKind.Record => type.IsRecord,
            TraitKind.Struct => type.Kind == TypeKind.Struct,
            TraitKind.Interface => type.Kind == TypeKind.Interface,
            TraitKind.Enum => type.Kind == TypeKind.Enum,
            TraitKind.Delegate => type.Kind == TypeKind.Delegate,
            TraitKind.Immutable => type.MutableMembers.Count == 0,
            TraitKind.AnyOf => trait.Of.Any(Has),
            TraitKind.AllOf => trait.Of.All(Has),
            TraitKind.Not => !Has(trait.Of[0]),
            _ => throw new InvalidOperationException($"The trait {trait.Kind} has no check. Add it to TraitFit."),
        };

        public string Miss(Trait trait) => trait.Kind switch {
            TraitKind.AllOf => Miss(trait.Of.First(t => !Has(t))),
            TraitKind.Immutable => $"it is not immutable ({string.Join(", ", type.MutableMembers)} can change)",
            TraitKind.Not => $"it is {trait.Of[0].Text}",
            _ => $"it is not {trait.Text}",
        };
    }
}
