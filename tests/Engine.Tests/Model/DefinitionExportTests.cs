namespace CheckModel.Tests;

using Facts.Infrastructure;
using Umpire.Architecture;
using Umpire.CheckModel.Export;
using Data = Umpire.CheckModel;

public sealed class DefinitionExportTests {
    static readonly Architecture[] definitions = [
        new EveryFormArchitecture(), new Umpire.Vsa.Definition.VsaArchitecture(),
        new Umpire.Kernels.PackArchitecture(new Umpire.Vsa.Definition.VsaArchitecture()),
        new EngineCore.Tests.BadArchitecture(), new PackVariant.Packs.Ecs.Definition.EcsArchitecture(),
        new UmpireEngine.EngineArchitecture(), new Spike.Charlie.Definition.CharlieArchitecture(),
    ];

    [TestCaseSource(nameof(definitions))]
    public void Each_decision_of_the_data_is_the_decision_of_the_definition(Architecture definition) {
        var resolved = new ResolvedArchitecture(definition);
        var data = TypeChains.Resolve(resolved);
        var parts = Data.Part.All(data);
        var decisions = new Data.Decisions(data, parts);
        var positions = resolved.Parts.Select((part, i) => KeyValuePair.Create(part, i)).ToDictionary();

        var different = new List<string>();
        foreach (var from in resolved.Parts) {
            foreach (var to in resolved.Parts) {
                foreach (var values in Scenarios(from, to)) {
                    var expected = resolved.DecisionFor(from, values.From, to, values.To);
                    var actual = decisions.Of(parts[positions[from]], values.From, parts[positions[to]], values.To);
                    if (Text(expected) != Text(actual)) {
                        different.Add($"{from.Path} -> {to.Path}: {Text(expected)}, not {Text(actual)}");
                    }
                }
            }
        }

        Assert.That(different, Is.Empty);
    }

    [TestCaseSource(nameof(definitions))]
    public void The_parts_of_the_data_are_the_parts_of_the_definition(Architecture definition) {
        var resolved = new ResolvedArchitecture(definition);
        var parts = Data.Part.All(TypeChains.Resolve(resolved));

        Assert.That(parts.Select(p => $"{p.Name}|{p.Path}|{p.External}|{string.Join(",", p.Types.Select(t => t.FullName))}"),
            Is.EqualTo(resolved.Parts.Select(p => $"{p.Name}|{p.Path}|{p.Assembly}|{string.Join(",", p.Types.Select(t => t.FullName))}")));
    }

    [TestCaseSource(nameof(definitions))]
    public void Each_statement_of_the_data_has_the_text_of_the_definition(Architecture definition) {
        var resolved = new ResolvedArchitecture(definition);
        var data = TypeChains.Resolve(resolved);
        var compiled = resolved.Compiled;

        Assert.Multiple(() => {
            Assert.That(data.Counts.Where(c => !c.IsRequired).Select(c => c.ToString()),
                Is.EqualTo(compiled.Book.Counts.Select(c => c.ToString())));
            Assert.That(data.Counts.Where(c => c.IsRequired).Count(), Is.EqualTo(compiled.Counts.Count - compiled.Book.Counts.Count));
            Assert.That(data.Matches.Select(m => m.ToString()), Is.EqualTo(compiled.Matches.Select(m => m.Rule)));
            Assert.That(data.Traits.Select(t => t.ToString()), Is.EqualTo(compiled.Traits.Select(t => t.Rule)));
            Assert.That(data.Places, Is.Empty);
        });
    }

    [TestCaseSource(nameof(definitions))]
    public void The_options_of_each_part_of_the_data_are_the_options_of_the_compiler(Architecture definition) {
        var resolved = new ResolvedArchitecture(definition);
        var parts = Data.Part.All(TypeChains.Resolve(resolved));
        var compiled = resolved.Compiled;

        Assert.That(parts.Select(p => $"{p.Path}: {p.Options}"),
            Is.EqualTo(resolved.Root.Walk().Skip(1).Select(p => $"{p.Path}: {Options(compiled.OptionsByPart[p])}")));
    }

    [TestCaseSource(nameof(definitions))]
    public void Two_writes_of_the_data_are_the_same_text(Architecture definition) {
        var first = DefinitionExport.Of(new ResolvedArchitecture(definition)).Write();
        var second = DefinitionExport.Of(new ResolvedArchitecture(definition)).Write();

        Assert.Multiple(() => {
            Assert.That(second, Is.EqualTo(first));
            Assert.That(first, Does.Not.Contain('\r'.ToString()));
        });
    }

    [Test]
    public void A_concept_with_no_facts_is_a_finding_and_matches_only_itself() {
        var resolved = new ResolvedArchitecture(new Umpire.Vsa.Definition.VsaArchitecture());

        var none = Data.DataResolve.Of(DefinitionExport.Of(resolved), new NoChains());
        var all = Data.DataResolve.Of(DefinitionExport.Of(resolved), TypeChains.Of(resolved));

        Assert.Multiple(() => {
            Assert.That(none.NoFacts, Has.Count.EqualTo(resolved.Parts.Select(p => p.Concept!.GetType()).Distinct().Count()));
            Assert.That(all.NoFacts, Is.Empty);
            Assert.That(none.Definition.Uses.Sum(u => u.Pairs.Count), Is.LessThan(all.Definition.Uses.Sum(u => u.Pairs.Count)));
        });
    }

    [Test]
    public void Each_trait_of_the_definition_API_has_a_form_as_data() {
        var traits = typeof(Trait).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Trait)) && t.GetConstructor(Type.EmptyTypes) is not null)
            .Select(t => (Trait)Activator.CreateInstance(t)!);

        Assert.That(traits.Select(t => TraitExport.Of(t).Text), Is.EqualTo(traits.Select(t => t.ToString())));
    }

    [Test]
    public void The_block_file_has_the_severities_of_the_config() {
        using var temp = new TempState();
        var state = temp.State;
        var config = new Dictionary<string, string> { ["umpire.ump020101.severity"] = "warning", ["umpire.max"] = "3", ["Umpire.Check.Mode"] = "warn" };

        var settings = BlockExport.Of(state, new BlockInput(temp.Block, ["App"]) {
            InnerBlocks = [Path.Combine(temp.Block, "Inner")],
            Config = config,
        });

        Assert.Multiple(() => {
            Assert.That(settings.SeverityOf("UMP020101", Data.Severity.Error), Is.EqualTo(Data.Severity.Warning));
            Assert.That(settings.Mode, Is.EqualTo(Data.CheckMode.Warn));
            Assert.That(settings.Severities, Has.Count.EqualTo(1));
            Assert.That(settings.InnerBlocks, Is.EqualTo(new[] { "Inner" }));
            Assert.That(state.BlockOf(settings), Is.EqualTo(Data.BlockPath.Full(temp.Block)));
        });
    }

    [Test]
    public void The_definition_sources_have_each_file_of_the_definition_folder_and_are_unknown_after_the_DLL() {
        using var temp = new TempState();
        var dll = typeof(EveryFormArchitecture).Assembly.Location;
        var file = Path.Combine(temp.Block, "EveryForm.cs");
        File.WriteAllText(file, "class A;");
        var sources = new Dictionary<string, string> { [typeof(EveryFormArchitecture).FullName!] = file };
        File.SetLastWriteTimeUtc(file, File.GetLastWriteTimeUtc(dll).AddHours(-1));
        var other = Path.Combine(temp.Block, "Helper.cs");
        File.WriteAllText(other, "class B;");
        sources["Helper"] = other;
        File.SetLastWriteTimeUtc(other, File.GetLastWriteTimeUtc(dll).AddHours(-1));
        var resolved = new ResolvedArchitecture(new EveryFormArchitecture());

        var marks = DefinitionSources.Of(resolved, temp.Block, sources);
        File.SetLastWriteTimeUtc(other, File.GetLastWriteTimeUtc(dll).AddHours(1));
        var late = DefinitionSources.Of(resolved, temp.Block, sources);

        Assert.Multiple(() => {
            Assert.That(marks.Select(m => m.Path), Is.SupersetOf(new[] { "EveryForm.cs", "Helper.cs" }));
            Assert.That(marks.All(m => DiskFiles.IsCurrent(m, temp.Block)), Is.True);
            Assert.That(DiskFiles.IsCurrent(late.Single(m => m.Path == "Helper.cs"), temp.Block), Is.False);
        });
    }

    [Test]
    public void The_definition_sources_of_a_pack_have_the_packed_definition() {
        using var temp = new TempState();
        var file = Path.Combine(temp.Block, "EveryForm.cs");
        File.WriteAllText(file, "class A;");
        var sources = new Dictionary<string, string> { [typeof(EveryFormArchitecture).FullName!] = file };
        var resolved = new ResolvedArchitecture(new Umpire.Kernels.PackArchitecture(new EveryFormArchitecture()));

        Assert.That(DefinitionSources.Of(resolved, temp.Block, sources).Select(m => m.Path), Has.Member("EveryForm.cs"));
    }

    static Data.PartOptions Options(PartOptions options) => new(
        Enum.Parse<Data.Permission>(options.DefaultPermission!.Value.ToString()),
        Enum.Parse<Data.Boundary>(options.Boundary!.Value.ToString()),
        options.UseSameConcept!.Value,
        Enum.Parse<Data.Depth>(options.Depth!.Value.ToString()),
        Enum.Parse<Data.Access>(options.Access!.Value.ToString()),
        options.Required!.Value);

    static string Text(Decision decision) =>
        $"{decision.Permission} by {decision.Rule?.Text} at {decision.Rule?.Access}";

    static string Text(Data.Decision decision) => $"{decision.Permission} by {decision.Rule} at {decision.Access}";

    static IEnumerable<Scenario> Scenarios(Part from, Part to) {
        var fromValues = from.Groups.ToDictionary(g => g.Name, _ => "a");
        return Values([.. to.Groups]).Select(toValues => new Scenario(fromValues, toValues));
    }

    static IEnumerable<Dictionary<string, string>> Values(IReadOnlyList<Part> groups) {
        IEnumerable<Dictionary<string, string>> all = [[]];
        foreach (var group in groups) {
            all = all.SelectMany(values => new[] { "a", "b" }.Select(v => new Dictionary<string, string>(values) { [group.Name] = v }));
        }
        return all;
    }

    sealed record Scenario(Dictionary<string, string> From, Dictionary<string, string> To);
}
