namespace CheckModel.Tests;

using System.Text.Json.Nodes;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;

public sealed class DefinitionTextTests {
    [Test]
    public void Definition_data_is_the_same_text_after_a_read() {
        var text = Samples.LayersData.Write();

        Assert.That(DefinitionData.Read(text).Write(), Is.EqualTo(text));
    }

    [Test]
    public void The_data_of_each_form_is_the_same_text_after_a_read() {
        var text = DefinitionFile.Of(new EveryFormDefinition()).Write();

        Assert.That(DefinitionData.Read(text).Write(), Is.EqualTo(text));
    }

    [Test]
    public void The_text_has_the_version_and_no_rule_text_and_no_rule_ID() {
        var text = Samples.LayersData.Write();
        var rules = JsonNode.Parse(text)!["rules"]!.AsArray();

        Assert.That(text, Does.Contain("\"version\":5").And.Not.Contain("Ui uses"));
        Assert.That(rules.Select(rule => rule!.AsObject().ContainsKey("id")), Has.None.True);
    }

    [Test]
    public void A_tag_with_no_data_is_a_word_and_a_tag_with_data_is_an_object() {
        var text = DefinitionFile.Of(new EveryFormDefinition()).Write();

        Assert.That(text, Does.Contain("\"sameConcept\"").And.Contain("\"closed\"")
            .And.Contain("{\"type\":\"under\",\"concept\":").And.Contain("{\"type\":\"atLeast\",\"value\":1}"));
    }

    [Test]
    public void The_rules_of_the_data_are_in_the_order_of_the_code() {
        var data = DefinitionFile.Of(new EveryFormDefinition());

        Assert.That(data.Rules.Select(rule => rule.Verb.Type), Is.EqualTo(new[] {
            "use", "are", "use", "use", "use", "use", "use", "count", "count", "countTypes", "countTypes", "onlyIn", "onlyIn",
        }));
    }

    [Test]
    public void A_type_place_rule_is_an_onlyIn_verb_with_the_kept_type_as_its_entry() {
        var data = DefinitionFile.Of(new EveryFormDefinition());

        var rules = data.Rules.Where(rule => rule.Verb is OnlyInVerb).ToList();
        var kept = rules.Select(rule => Name(data, rule.Selection.Entries.Single().Type));
        var places = rules.Select(rule => ((OnlyInVerb)rule.Verb).Selection)
            .Select(places => $"{string.Join(",", places.Entries.Select(e => Short(data, e.Type)))}|{Filters(data, places.Filters)}");

        Assert.Multiple(() => {
            Assert.That(kept, Is.EqualTo(new[] { "System.Text.StringBuilder", "System.ObsoleteAttribute" }));
            Assert.That(places, Is.EqualTo(new[] { "Inner,Request|", "Module|under Module" }));
        });
    }

    [Test]
    public void A_type_place_rule_of_a_concept_keeps_the_scope_of_the_concept_in_its_places() {
        var data = DefinitionFile.Of(new ScopedPlaceDefinition());

        var places = ((OnlyInVerb)data.Rules.Single().Verb).Selection;

        Assert.Multiple(() => {
            Assert.That(places.Entries.Select(e => Short(data, e.Type)), Is.EqualTo(new[] { "Item" }));
            Assert.That(Filters(data, places.Filters), Is.EqualTo("under Shelf"));
        });
    }

    [Test]
    public void An_onlyIn_place_with_a_bad_type_index_fails() {
        var text = DefinitionFile.Of(new ScopedPlaceDefinition()).Write();
        var bad = text.Replace("\"onlyIn\",\"selection\":{\"entries\":[{\"type\":", "\"onlyIn\",\"selection\":{\"entries\":[{\"type\":9");

        Assert.That(() => DefinitionData.Read(bad), Throws.TypeOf<FormatException>().With.Message.Contains("type index"));
    }

    [Test]
    public void A_joined_trait_is_one_node_with_all_its_items() {
        var data = DefinitionFile.Of(new EveryFormDefinition());

        var trait = (TraitTag)data.Rules.Select(rule => rule.Verb).OfType<AreVerb>().Single().Trait;

        Assert.Multiple(() => {
            Assert.That(trait.Type, Is.EqualTo(TraitTag.AllOf));
            Assert.That(trait.Of.Cast<TraitTag>().Select(t => t.Type), Is.EqualTo(new[] { TraitTag.Not, TraitTag.AnyOf, "sealed" }));
            Assert.That(trait.Of.Cast<TraitTag>().ElementAt(1).Of.Cast<TraitTag>().Select(t => t.Type), Is.EqualTo(new[] { "record", "struct", "enum" }));
        });
    }

    [Test]
    public void A_target_keeps_each_tag_as_a_modifier_and_two_values_of_one_key_stay() {
        var data = DefinitionFile.Of(new JoinedTagsDefinition());

        var words = data.Rules.Select(rule => ((UseVerb)rule.Verb).Selection.Entries.Single().Modifiers)
            .Select(modifiers => string.Join(",", modifiers.Cast<Modifier>().Select(m => m.Type)));

        Assert.That(words, Is.EqualTo(new[] { "self,internal", "internal,public" }));
    }

    [Test]
    public void An_outside_filter_is_an_under_filter_with_the_modifier_not() {
        var data = DefinitionFile.Of(new OutsideDefinition());

        var filters = data.Rules.Where(rule => rule.Verb is UseVerb).SelectMany(rule => new[] { rule.Selection, ((UseVerb)rule.Verb).Selection })
            .SelectMany(selection => selection.Filters.Concat(selection.Entries.SelectMany(entry => entry.Filters))).Cast<UnderFilter>().ToList();

        Assert.Multiple(() => {
            Assert.That(filters.Select(f => Short(data, f.Concept)), Is.EqualTo(new[] { "Shelf", "Crate" }));
            Assert.That(filters.Select(f => f.IsNot), Is.All.True);
        });
    }

    [Test]
    public void An_under_filter_with_another_modifier_fails() {
        var text = DefinitionFile.Of(new OutsideDefinition()).Write();
        var bad = text.Replace("\"modifiers\":[\"not\"]", "\"modifiers\":[\"other\"]");

        Assert.Multiple(() => {
            Assert.That(bad, Is.Not.EqualTo(text));
            Assert.That(() => DefinitionData.Read(bad), Throws.TypeOf<FormatException>().With.Message.Contains("takes only not"));
        });
    }

    [Test]
    public void A_part_tag_withChildren_is_a_modifier_of_the_part_row() {
        var data = DefinitionFile.Of(new OutsideDefinition());

        var shelf = data.Parts.Single(part => Short(data, part.Concept) == "Shelf");

        Assert.That(shelf.Modifiers.OfType<Modifier>().Select(m => m.Type), Is.EqualTo(new[] { "open", "withChildren" }));
    }

    [Test]
    public void A_rule_gives_its_text() =>
        Assert.That(new RuleText(Samples.LayersData).Of(Samples.LayersData.Rules[0]), Is.EqualTo("Ui uses Data"));

    [TestCase("\"version\":5", "\"version\":9")]
    [TestCase("\"version\":5", "\"version\":4")]
    [TestCase("\"parts\"", "\"pieces\"")]
    [TestCase("\"use\"", "\"never\"")]
    [TestCase("\"concept\"", "\"piece\"")]
    public void A_text_of_another_shape_fails(string name, string replacement) =>
        Assert.That(() => DefinitionData.Read(Samples.LayersData.Write().Replace(name, replacement)), Throws.TypeOf<FormatException>());

    [Test]
    public void A_text_of_another_version_is_not_current() {
        Assert.Multiple(() => {
            Assert.That(DefinitionData.IsCurrent(Samples.LayersData.Write()), Is.True);
            Assert.That(DefinitionData.IsCurrent("{\"format\":2,\"name\":\"Layers\"}"), Is.False);
        });
    }

    [Test]
    public void A_field_that_is_missing_fails() =>
        Assert.That(() => DefinitionData.Read("{\"version\":5}"), Throws.TypeOf<FormatException>().With.Message.Contains("name"));

    [TestCase("")]
    [TestCase("{")]
    [TestCase("{\"version\":5,}")]
    [TestCase("{\"version\":5} x")]
    [TestCase("{\"version\":\"1\"}")]
    [TestCase("{\"version\":{}}")]
    [TestCase("{\"version\":5,\"name\":{\"a\":1}}")]
    public void A_text_that_is_not_the_JSON_of_definition_data_fails(string text) =>
        Assert.That(() => DefinitionData.Read(text), Throws.TypeOf<FormatException>());

    [Test]
    public void A_name_with_special_characters_is_the_same_after_a_read() {
        var data = Samples.LayersData with { Types = [new DataType("a \"b\" \\ \n\t\u0001 é", "Sample", []), .. Samples.LayersData.Types.Skip(1)] };

        Assert.That(DefinitionData.Read(data.Write()).NameType.FullName, Is.EqualTo(data.NameType.FullName));
    }

    static string Name(DefinitionData data, int type) => data.Types[type].Name;

    static string Short(DefinitionData data, int type) => Name(data, type).Split('.', '+').Last();

    static string Filters(DefinitionData data, IReadOnlyList<IFilter> filters) =>
        string.Join(",", filters.Select(f => $"{f.Type} {Short(data, f.Concept)}"));
}
