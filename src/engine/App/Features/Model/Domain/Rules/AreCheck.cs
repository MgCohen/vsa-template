namespace Umpire.CheckModel;

using Operations.Domain.Shared;
using Umpire.Architecture;

public sealed class AreCheck : ArchCheck {
    static readonly Code wrongTrait = new(RuleCodes.WrongTrait, "A type does not have the trait of an are rule");

    // The key of the fix data: the trait that the type must have.
    public const string TraitKey = "trait";

    public override IReadOnlyList<Code> Codes => [wrongTrait];

    public override void Check(CheckInput input, Report report) {
        foreach (var type in input.Model.Types) {
            Check(input, type, report);
        }
    }

    protected override void Check(TypeName name, CheckInput input, Report report) {
        if (input.Model.Find(new TypeRef(name.FullName, name.Assembly)) is { } type) {
            Check(input, type, report);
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
            if (rule.Verb is not AreVerb { Trait: var trait } || !Covers(data, rule.Selection, instance.Part)) {
                continue;
            }
            var fit = new TraitFit(type.Tags);
            if (isNested && !trait.ReadsNestedTypes || fit.Has(trait)) {
                continue;
            }
            var file = instance.Files[0];
            var position = input.Files.Find(file, type.Ref.Name.Split('`')[0], 0, true) ?? SourcePosition.None;
            var ruleText = $"{Text(data, rule.Selection)} types are {trait}";
            var text = $"{type.Ref.Name} is in {instance.Where}, but {fit.Miss(trait)}, so it breaks the rule "
                + $"\"{ruleText}\". Change the type, or move it to another part.";
            var finding = new Finding(wrongTrait.Id, FindingSeverity.Error, text, file, position.Line, position.Column, Subject: type.Ref) {
                Rule = ruleText,
                Part = instance.Part.Id,
                Instance = instance.Path,
                Data = new Dictionary<string, string> { [TraitKey] = trait.Text },
            };
            report.Add(finding, input.Trust.IsSure(type.Ref));
        }
    }

    static bool Covers(DefinitionData data, Selection selection, Part part) => selection.Entries.Any(entry =>
        part.Is(data.Types[entry.Concept].Name)
        && selection.Filters.Concat(entry.Filters).All(f => part.IsUnder(data.Types[f.Concept].Name)));

    internal static string Text(DefinitionData data, Selection selection) =>
        string.Join(" and ", selection.Entries.Select(entry => Text(data, selection, entry)));

    static string Text(DefinitionData data, Selection selection, SelectionEntry entry) {
        var concept = data.Types[entry.Concept].TypeName.Display;
        var options = OptionTags.Read(entry.Tags);
        var named = new object?[] { options.Access, options.Depth, options.Boundary }.OfType<object>().ToList();
        var filters = selection.Filters.Concat(entry.Filters)
            .Select(f => $"{FilterWord(f)}<{data.Types[f.Concept].TypeName.Display}>");
        var head = named.Count == 0 ? concept : $"{concept}({string.Join(", ", named)})";
        return string.Join(" ", new[] { head }.Concat(filters));
    }

    static string FilterWord(IFilter filter) => filter is InFilter pair ? pair.IsOther ? "InOther" : "InSame" : "Under";

    sealed class TraitFit(IReadOnlyTagSet<TypeTag> tags) {
        IReadOnlyList<string> Mutable => tags.Find<TypeTag.Mutable>()?.Members ?? [];

        public bool Has(Trait trait) => trait switch {
            TagTrait tag => tag.IsIn(tags),
            AnyOfTrait any => any.Of.Any(Has),
            AllOfTrait all => all.Of.All(Has),
            NotTrait not => !Has(not.Of),
            _ => throw new InvalidOperationException(
                $"The trait {trait.GetType().Name} has no check. Add it to AreCheck."),
        };

        public string Miss(Trait trait) => trait switch {
            AllOfTrait { OfAClass: null } all => Miss(all.Of.First(t => !Has(t))),
            NotTrait { IsImmutable: true } => $"it is not immutable ({string.Join(", ", Mutable)} can change)",
            NotTrait not => $"it is {not.Of.Text}",
            _ => $"it is not {trait.Text}",
        };
    }
}
