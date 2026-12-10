namespace CheckModel.Tests;

using Facts.Infrastructure.Json;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Api = Umpire.Architecture;

[Parallelizable(ParallelScope.Self)]
public sealed class TraitDataTests {
    static readonly Dictionary<string, Api.Trait> traits = new(StringComparer.Ordinal) {
        ["static"] = Api.Trait.Static,
        ["abstract"] = Api.Trait.Abstract,
        ["sealed"] = Api.Trait.Sealed,
        ["record"] = Api.Trait.Record,
        ["struct"] = Api.Trait.Struct,
        ["interface"] = Api.Trait.Interface,
        ["enum"] = Api.Trait.Enum,
        ["delegate"] = Api.Trait.Delegate,
        ["immutable"] = Api.Trait.Immutable,
        ["sealed and not abstract"] = Api.Trait.Sealed & !Api.Trait.Abstract,
        ["not (enum or delegate)"] = !(Api.Trait.Enum | Api.Trait.Delegate),
    };

    [TestCase("static", "\"static\"")]
    [TestCase("abstract", "{\"allOf\":[\"abstract\",\"kind:class\"]}")]
    [TestCase("sealed", "{\"allOf\":[\"sealed\",\"kind:class\"]}")]
    [TestCase("record", "\"record\"")]
    [TestCase("struct", "\"kind:struct\"")]
    [TestCase("interface", "\"kind:interface\"")]
    [TestCase("enum", "\"kind:enum\"")]
    [TestCase("delegate", "\"kind:delegate\"")]
    [TestCase("immutable", "{\"not\":[\"mutable\"]}")]
    [TestCase(
        "sealed and not abstract",
        "{\"allOf\":[{\"allOf\":[\"sealed\",\"kind:class\"]},{\"not\":[{\"allOf\":[\"abstract\",\"kind:class\"]}]}]}")]
    [TestCase("not (enum or delegate)", "{\"not\":[{\"anyOf\":[\"kind:enum\",\"kind:delegate\"]}]}")]
    public void A_trait_is_tag_names_in_the_data_and_keeps_its_text(string text, string data) {
        IVerb verb = new AreVerb(AreVerb.Are, TraitExport.Of(traits[text]));

        var written = JsonFiles.Default.Write(verb);
        var read = (AreVerb)JsonFiles.Default.Read<IVerb>(written)!;

        Assert.Multiple(() => {
            Assert.That(Compact(written), Does.Contain($"\"trait\":{data}"));
            Assert.That(read.Trait.Text, Is.EqualTo(text));
            Assert.That(JsonFiles.Default.Write(read), Is.EqualTo(written));
        });
    }

    [TestCase("\"Sealed\"", "is not the name of a type tag")]
    [TestCase("\"same-concept:uses\"", "is not the name of a type tag")]
    [TestCase("{\"allOf\":[\"static\"]}", "needs two or more traits")]
    [TestCase("{\"not\":[\"static\",\"record\"]}", "needs one trait")]
    [TestCase("{\"oneOf\":[\"static\",\"record\"]}", "is not allOf, anyOf or not")]
    [TestCase("{\"not\":[\"static\"],\"anyOf\":[]}", "only one key")]
    [TestCase("3", "is a tag name, or an object")]
    [TestCase("{}", "The trait key (none) is not allOf, anyOf or not")]
    public void A_wrong_trait_names_the_problem(string trait, string problem) =>
        Assert.That(() => JsonFiles.Default.Read<IVerb>($"{{\"type\":\"are\",\"trait\":{trait}}}"),
            Throws.InstanceOf<Exception>().With.Message.Contains(problem));

    [Test]
    public void An_all_of_a_record_and_kind_class_keeps_both_halves_in_its_text() {
        var text = "{\"type\":\"are\",\"trait\":{\"allOf\":[\"record\",\"kind:class\"]}}";

        var read = (AreVerb)JsonFiles.Default.Read<IVerb>(text)!;

        Assert.That(read.Trait.Text, Is.EqualTo("record and class"));
    }

    static string Compact(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
}
