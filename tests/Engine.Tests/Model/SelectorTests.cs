namespace CheckModel.Tests;

using Umpire.Architecture;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Count = Umpire.Architecture.Count;
using Definition = Umpire.Architecture.Definition;
using Rule = Umpire.Architecture.Rule;
using TraitRule = Umpire.Architecture.TraitRule;
using Data = Umpire.CheckModel;
using StateHelpers;

public sealed class SelectorTests {
    [TestCaseSource(typeof(DefinitionExportTests), nameof(DefinitionExportTests.Definitions))]
    public void The_subjects_of_each_count_trait_and_place_are_the_subjects_of_the_compiler(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var (selector, parts) = Load(resolved, TypeChains.Of(resolved));
        var compiled = resolved.Compiled;
        var position = Positions(resolved);
        var rules = selector.Rules();
        var statements = compiled.Book.Statements;
        var counts = 0;
        var traits = 0;
        var places = 0;

        var different = new List<string>();
        for (var i = 0; i < statements.Count; i++) {
            IReadOnlyList<Umpire.Architecture.Part>? expected = statements[i] switch {
                Count => compiled.Counts[counts++].Subjects,
                TraitRule => compiled.Traits[traits++].Subjects,
                PlaceLimit => compiled.Places[places++].Places,
                _ => null,
            };
            var actual = statements[i] is PlaceLimit ? rules[i].Targets!.Parts : rules[i].Subjects.Parts;
            if (expected is not null && !Same(expected.Select(p => position[p]), actual.Select(p => p.Position))) {
                different.Add($"{statements[i]}: {string.Join(",", expected.Select(p => p.Path))}, not {string.Join(",", actual.Select(p => p.Path))}");
            }
        }

        Assert.That(different, Is.Empty);
    }

    [TestCaseSource(typeof(DefinitionExportTests), nameof(DefinitionExportTests.Definitions))]
    public void The_subjects_and_targets_of_each_use_rule_are_the_parts_of_its_compiler_pairs(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var (selector, _) = Load(resolved, TypeChains.Of(resolved));
        var position = Positions(resolved);
        var rules = selector.Rules();
        var statements = resolved.Compiled.Book.Statements;

        var missing = new List<string>();
        for (var i = 0; i < statements.Count; i++) {
            if (statements[i] is not Rule rule) {
                continue;
            }
            var from = rules[i].Subjects.Parts.Select(p => p.Position).ToHashSet();
            var to = rules[i].Targets!.Parts.Select(p => p.Position).ToHashSet();
            var pairs = resolved.UseRules.Where(pair => pair.Text == rule.ToString()).ToList();
            missing.AddRange(pairs
                .Where(pair => !from.Contains(position[pair.From]) || !to.Contains(position[pair.To]))
                .Select(pair => $"{rule}: {pair.From.Path} -> {pair.To.Path}"));
            if (pairs.Count > 0) {
                var compiledFrom = pairs.Select(pair => position[pair.From]).ToHashSet();
                var compiledTo = pairs.Select(pair => position[pair.To]).ToHashSet();
                missing.AddRange(from.Where(p => !compiledFrom.Contains(p)).Select(p => $"{rule}: extra subject {p}"));
                var unpaired = rules[i].Targets!.Entries.Where(e => e.PairFilters.Count == 0).SelectMany(e => e.Parts).Select(p => p.Position);
                missing.AddRange(unpaired.Where(p => !compiledTo.Contains(p)).Select(p => $"{rule}: extra target {p}"));
            }
        }

        Assert.That(missing, Is.Empty);
    }

    [TestCaseSource(typeof(DefinitionExportTests), nameof(DefinitionExportTests.Definitions))]
    public void The_text_and_parts_of_each_rule_and_match_are_those_of_the_resolved_rule(Definition definition) {
        var resolved = new ResolvedDefinition(definition);
        var data = DefinitionData.Read(DefinitionExport.Of(resolved).Write());
        var old = Data.DataResolve.Of(data, TypeChains.Of(resolved)).Definition;
        var selector = Load(resolved, TypeChains.Of(resolved)).Selector;
        var rules = selector.Rules();
        var matches = selector.Matches();

        Assert.Multiple(() => {
            Assert.That(Texts<UseVerb>(rules), Is.EqualTo(old.Uses.Where(u => !u.IsSameConcept).Select(u => u.ToString())));
            Assert.That(Texts<ICountVerb>(rules), Is.EqualTo(old.Counts.Where(c => !c.IsRequired).Select(c => c.ToString())));
            Assert.That(Texts<AreVerb>(rules), Is.EqualTo(old.Traits.Select(t => t.ToString())));
            Assert.That(matches.Select(m => m.Text), Is.EqualTo(old.Matches.Select(m => m.ToString())));
            Assert.That(matches.Select(m => Positions(m.Subjects)), Is.EqualTo(old.Matches.Select(m => string.Join(",", m.Parts))));
            Assert.That(matches.Select(m => Positions(m.Targets!)), Is.EqualTo(old.Matches.Select(m => string.Join(",", m.TakenParts))));
        });
    }

    [Test]
    public void A_base_concept_selects_the_parts_of_each_kind() {
        var resolved = new ResolvedDefinition(new Umpire.Vsa.Definition.VsaDefinition());
        var (selector, _) = Load(resolved, TypeChains.Of(resolved));

        var subjects = selector.Of(Select(selector, typeof(Umpire.Kernels.Blocks.Module)), SelectMode.Match);

        Assert.That(subjects.Parts.Select(Short).Distinct(), Is.SupersetOf(new[] { "Feature", "Plugin" }));
    }

    [Test]
    public void A_base_concept_with_no_facts_selects_only_its_own_parts() {
        var resolved = new ResolvedDefinition(new Umpire.Vsa.Definition.VsaDefinition());
        var (selector, _) = Load(resolved, new NoChains());

        var subjects = selector.Of(Select(selector, typeof(Umpire.Kernels.Blocks.Module)), SelectMode.Match);

        Assert.Multiple(() => {
            Assert.That(subjects.Parts.Select(Short), Has.None.EqualTo("Feature").And.None.EqualTo("Plugin"));
            Assert.That(subjects.Types.Select(t => t.FullName), Is.EqualTo(new[] { typeof(Umpire.Kernels.Blocks.Module).FullName }));
        });
    }

    [TestCase(false, ExpectedResult = new[] { "Item" })]
    [TestCase(true, ExpectedResult = new[] { "Item" })]
    public string[] An_under_or_outside_filter_keeps_the_parts_on_its_side(bool outside) {
        var resolved = new ResolvedDefinition(new OutsideDefinition());
        var (selector, _) = Load(resolved, TypeChains.Of(resolved));
        var shelf = Index(selector, typeof(OutsideDefinition.Shelf));
        var modifiers = outside ? new IModifier[] { new Modifier(Modifier.Not) } : [];
        var filter = new UnderFilter(UnderFilter.Under, shelf, modifiers);

        var parts = selector.Of(new Selection([new SelectionEntry(Index(selector, typeof(OutsideDefinition.Item)), [], [])], [filter]), SelectMode.Match).Parts;

        Assert.That(parts.Select(p => p.Ancestry.Any(a => Short(a) == "Shelf")), Is.All.EqualTo(!outside));
        return [.. parts.Select(Short)];
    }

    [Test]
    public void A_pair_filter_does_not_change_the_parts_and_stays_with_its_entry() {
        var resolved = new ResolvedDefinition(new OutsideDefinition());
        var (selector, _) = Load(resolved, TypeChains.Of(resolved));
        var item = Index(selector, typeof(OutsideDefinition.Item));
        var note = Index(selector, typeof(OutsideDefinition.Note));
        var pair = new InFilter(InFilter.In, Index(selector, typeof(OutsideDefinition.Shelf)), []);

        var plain = selector.Of(new Selection([new SelectionEntry(item, [], [])], []), SelectMode.Match);
        var paired = selector.Of(new Selection([new SelectionEntry(item, [], [pair]), new SelectionEntry(note, [], [])], []), SelectMode.Match);

        Assert.Multiple(() => {
            Assert.That(paired.Entries[0].Parts, Is.EqualTo(plain.Parts));
            Assert.That(paired.Entries[0].PairFilters, Is.EqualTo(new[] { pair }));
            Assert.That(paired.Entries[1].PairFilters, Is.Empty);
        });
    }

    [TestCase("self", 1)]
    [TestCase("withChildren", 2)]
    public void A_reach_selection_takes_the_child_parts_unless_the_depth_is_self(string depth, int count) {
        var resolved = new ResolvedDefinition(new OutsideDefinition());
        var (selector, _) = Load(resolved, TypeChains.Of(resolved));
        var shelf = Index(selector, typeof(OutsideDefinition.Shelf));

        var parts = selector.Of(new Selection([new SelectionEntry(shelf, [new Modifier(depth)], [])], []), SelectMode.Reach).Parts;

        Assert.That(parts.Count(p => Short(p) != "Note"), Is.EqualTo(count));
    }

    [Test]
    public void An_entry_of_a_type_that_is_not_a_concept_is_a_plain_type() {
        var data = DefinitionFile.Of(new EveryFormDefinition());
        var resolved = new ResolvedDefinition(new EveryFormDefinition());
        var (selector, _) = Load(resolved, TypeChains.Of(resolved));

        var kept = selector.Rules().Where(rule => rule.Verb is OnlyInVerb).Select(rule => rule.Subjects).ToList();

        Assert.Multiple(() => {
            Assert.That(kept.SelectMany(s => s.Parts), Is.Empty);
            Assert.That(kept.SelectMany(s => s.Types).Select(t => t.FullName), Is.EqualTo(new[] { "System.Text.StringBuilder", "System.ObsoleteAttribute" }));
            Assert.That(data.Rules, Has.Count.EqualTo(selector.Rules().Count));
        });
    }

    [Test]
    public void The_bindings_and_instances_of_the_subjects_are_those_of_their_parts() {
        var resolved = new ResolvedDefinition(new OutsideDefinition());
        var (_, parts) = Load(resolved, TypeChains.Of(resolved));
        var items = parts.Where(p => Short(p) == "Item").ToList();
        var note = parts.First(p => Short(p) == "Note");
        var bindings = new[] {
            new TypeBinding(items[0], new TypeName("App.ItemA", "App"), ["a.cs"]),
            new TypeBinding(note, new TypeName("App.NoteA", "App"), ["b.cs"]),
        };
        var map = new Map(bindings, _ => null);
        var data = DefinitionExport.Of(resolved);
        var resolution = Data.DataResolve.Of(data, TypeChains.Of(resolved));
        var selector = new Selector(data, parts, resolution.Bases, map);

        var subjects = selector.Of(new Selection([new SelectionEntry(Index(selector, typeof(OutsideDefinition.Item)), [], [])], []), SelectMode.Match);

        Assert.Multiple(() => {
            Assert.That(subjects.Bindings.Select(b => b.Type.FullName), Is.EqualTo(new[] { "App.ItemA" }));
            Assert.That(subjects.Holds(bindings[1]), Is.False);
        });
    }

    static (Selector Selector, IReadOnlyList<Data.Part> Parts) Load(ResolvedDefinition resolved, IConceptChains chains) {
        var data = DefinitionData.Read(DefinitionExport.Of(resolved).Write());
        var resolution = Data.DataResolve.Of(data, chains);
        var parts = Data.Part.All(resolution.Definition);
        return (new Selector(data, parts, resolution.Bases, new Map([], _ => null)), parts);
    }

    static string Positions(Subjects subjects) => string.Join(",", subjects.Parts.Select(p => p.Position));

    static IEnumerable<string> Texts<TVerb>(IReadOnlyList<LoadedRule> rules) => rules.Where(r => r.Verb is TVerb).Select(r => r.Text);

    static Dictionary<Umpire.Architecture.Part, int> Positions(ResolvedDefinition resolved) =>
        resolved.Parts.Select((part, i) => KeyValuePair.Create(part, i)).ToDictionary();

    static bool Same(IEnumerable<int> expected, IEnumerable<int> actual) => expected.ToHashSet().SetEquals(actual);

    static int Index(Selector selector, Type type) =>
        selector.Data.Types.Select((t, i) => (t, i)).Single(pair => pair.t.Name == type.FullName).i;

    static string Short(Data.Part part) => part.Name.Split('.').Last();

    static Selection Select(Selector selector, Type concept) => new([new SelectionEntry(Index(selector, concept), [], [])], []);
}
