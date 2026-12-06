namespace CheckModel.Tests;

using Facts.Infrastructure.Json;
using Umpire.CheckModel;

public sealed class TraitTextTests {
    [TestCase("static")]
    [TestCase("record or abstract")]
    [TestCase("sealed and record and not struct")]
    [TestCase("not (enum or delegate)")]
    [TestCase("immutable and (record or struct)")]
    public void A_trait_text_reads_back_to_the_same_text(string text) =>
        Assert.That(Trait.Parse(text).Text, Is.EqualTo(text));

    [Test]
    public void A_tab_or_a_new_line_separates_two_words() =>
        Assert.That(Trait.Parse("sealed\tand\nrecord").Text, Is.EqualTo("sealed and record"));

    [Test]
    public void An_are_verb_writes_its_trait_as_one_text() {
        IVerb verb = new AreVerb(AreVerb.Are, Trait.Parse("sealed and not abstract"));

        var text = JsonFiles.Default.Write(verb);

        Assert.Multiple(() => {
            Assert.That(text, Does.Contain("\"trait\": \"sealed and not abstract\""));
            Assert.That(JsonFiles.Default.Write(JsonFiles.Default.Read<IVerb>(text)), Is.EqualTo(text));
        });
    }

    [TestCase("", "ends before")]
    [TestCase("Sealed", "is not a trait")]
    [TestCase("anyOf", "is not a trait")]
    [TestCase("sealed and record or struct", "mixes")]
    [TestCase("(sealed or record", "has no \")\"")]
    [TestCase("sealed record", "more words")]
    public void A_wrong_trait_text_names_the_problem(string text, string problem) =>
        Assert.That(() => Trait.Parse(text), Throws.TypeOf<FormatException>().With.Message.Contains(problem));
}
