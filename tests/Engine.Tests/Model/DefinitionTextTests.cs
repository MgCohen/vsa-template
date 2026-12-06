namespace CheckModel.Tests;

using System.Text.Json.Nodes;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;

public sealed class DefinitionTextTests {
    [Test]
    public void Definition_data_is_the_same_text_after_a_read() {
        var text = Samples.LayersData.Write();

        Assert.That(DefinitionJson.Read(text).Write(), Is.EqualTo(text));
    }

    [Test]
    public void The_data_of_each_form_is_the_same_text_after_a_read() {
        var text = DefinitionFile.Of(new EveryFormDefinition()).Write();

        Assert.That(DefinitionJson.Read(text).Write(), Is.EqualTo(text));
    }

    [Test]
    public void The_text_has_the_version_and_no_rule_text_and_no_rule_ID() {
        var text = Samples.LayersData.Write();
        var rules = JsonNode.Parse(text)!["data"]!["rules"]!.AsArray();

        Assert.That(text, Does.Contain("\"version\": 9").And.Not.Contain("Ui uses"));
        Assert.That(rules.Select(rule => rule!.AsObject().ContainsKey("id")), Has.None.True);
    }

    [Test]
    public void The_tags_are_key_value_texts_and_a_verb_with_data_is_an_object() {
        var text = DefinitionFile.Of(new EveryFormDefinition()).Write();

        Assert.That(text, Does.Contain("\"same-concept:uses\"").And.Contain("\"boundary:closed\"")
            .And.Contain("\"type\": \"under\"").And.Contain("\"type\": \"atLeast\""));
    }

    [Test]
    public void A_rule_gives_its_text() =>
        Assert.That(Samples.Layers.Uses[0].ToString(), Is.EqualTo("Ui uses Data"));

    [TestCase("\"version\": 9", "\"version\": 10")]
    [TestCase("\"parts\"", "\"pieces\"")]
    [TestCase("\"use\"", "\"never\"")]
    [TestCase("\"concept\"", "\"piece\"")]
    [TestCase("\"tags\": []", "\"tags\": [\"sealed\"]")]
    public void A_text_of_another_shape_fails(string name, string replacement) =>
        Assert.That(() => DefinitionJson.Read(Samples.LayersData.Write().Replace(name, replacement)), Throws.TypeOf<FormatException>());

    [Test]
    public void A_text_of_another_version_is_not_current() {
        Assert.Multiple(() => {
            Assert.That(DefinitionJson.IsCurrent(Samples.LayersData.Write()), Is.True);
            Assert.That(DefinitionJson.IsCurrent("{\"format\":2,\"name\":\"Layers\"}"), Is.False);
        });
    }

    [Test]
    public void A_field_that_is_missing_fails() =>
        Assert.That(() => DefinitionJson.Read($"{{\"id\":\"A\",\"data\":{{\"version\":{DefinitionData.CurrentVersion}}}}}"), Throws.TypeOf<FormatException>().With.Message.Contains("name"));

    [TestCase("")]
    [TestCase("{")]
    [TestCase("{\"version\":4,}")]
    [TestCase("{\"version\":4} x")]
    [TestCase("{\"version\":\"1\"}")]
    [TestCase("{\"version\":{}}")]
    [TestCase("{\"version\":8,\"name\":{\"a\":1}}")]
    [TestCase("{\"version\":8,\"name\":\"A\",\"extra\":1}")]
    public void A_text_that_is_not_the_JSON_of_definition_data_fails(string data) =>
        Assert.That(() => DefinitionJson.Read("{\"id\":\"A\",\"data\":" + data + "}"), Throws.TypeOf<FormatException>());

    [TestCase(5, "\"modifiers\": [\"self\"]")]
    [TestCase(6, "\"trait\": { \"type\": \"not\", \"of\": [\"static\"] }")]
    [TestCase(8, "\"trait\": \"not static\"")]
    public void A_file_of_an_old_version_gives_the_version_error(int version, string field) {
        var text = $"{{\"id\":\"A\",\"data\":{{\"version\":{version},\"rules\":[{{{field}}}]}}}}";

        Assert.That(() => DefinitionJson.Read(text),
            Throws.TypeOf<FormatException>().With.Message.Contains($"the version {version}"));
    }

    [Test]
    public void Two_values_of_one_key_are_a_data_error() {
        var data = Samples.LayersData with { Tags = OptionTags.Set([Umpire.Architecture.Permission.Allow, Umpire.Architecture.Permission.Deny]) };

        Assert.That(() => DefinitionJson.Read(data.Write()),
            Throws.TypeOf<FormatException>().With.Message.Contains("more than one Permission tag"));
    }

    [Test]
    public void A_name_with_special_characters_is_the_same_after_a_read() {
        var data = Samples.LayersData with { Types = [new DataType("a \"b\" \\ \n\t\u0001 é", "Sample", OptionTags.Set()), .. Samples.LayersData.Types.Skip(1)] };

        Assert.That(DefinitionJson.Read(data.Write()).NameType.FullName, Is.EqualTo(data.NameType.FullName));
    }
}
