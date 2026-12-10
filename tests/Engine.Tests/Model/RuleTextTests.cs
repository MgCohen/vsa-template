namespace CheckModel.Tests;

using Facts.Infrastructure.Json;
using Umpire.Architecture;
using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class RuleTextTests {
    static readonly TagTypes tags = TagTypes.Scan(JsonFiles.TagAssemblies);

    static readonly DataNames names = new(
        [Type("Sample.Ui"), Type("Sample.Data"), Type("Sample.Feature"), Type("Other.Data")],
        name => tags.TypeOf(name) is not null);

    [TestCase("Ui (under:Feature) Sample.Data")]
    [TestCase("Ui depth:self Other.Data under:Feature")]
    [TestCase("Ui Sample.Data in:Feature other")]
    public void A_selection_is_the_same_text_after_a_read(string text) =>
        Assert.That(RuleText.Selection(RuleText.SelectionOf(text, names, tags), names, tags), Is.EqualTo(text));

    [TestCase("use permission:deny Sample.Data access:internal in:Feature other")]
    [TestCase("count depth:self Ui atLeast:1 atMost:3")]
    [TestCase("countTypes one-kind Feature exactly:2")]
    [TestCase("match Ui in:Feature")]
    public void A_verb_is_the_same_text_after_a_read(string text) =>
        Assert.That(RuleText.Verb(RuleText.VerbOf(text, null, names, tags), names, tags), Is.EqualTo(text));

    [Test]
    public void The_own_filters_of_an_entry_are_not_the_shared_filters() {
        var selection = RuleText.SelectionOf("Ui (under:Feature) Sample.Data", names, tags);

        Assert.Multiple(() => {
            Assert.That(selection.Entries[0].Filters, Has.Count.EqualTo(1));
            Assert.That(selection.Entries[1].Filters, Is.Empty);
            Assert.That(selection.Filters, Is.Empty);
        });
    }

    [TestCase("Ui (under:Feature")]
    [TestCase("under:Feature Ui")]
    [TestCase("Ui sealed")]
    [TestCase("Ui under:Feature other")]
    [TestCase("Ui Data")]
    [TestCase("Ui  Feature")]
    public void A_bad_selection_fails(string text) =>
        Assert.That(() => RuleText.SelectionOf(text, names, tags), Throws.TypeOf<FormatException>());

    [TestCase("count Ui Feature")]
    [TestCase("count Ui depth:self")]
    [TestCase("use Ui atLeast:1")]
    [TestCase("are")]
    [TestCase("never Ui")]
    public void A_bad_verb_fails(string text) =>
        Assert.That(() => RuleText.VerbOf(text, null, names, tags), Throws.TypeOf<FormatException>());

    [Test]
    public void A_name_is_the_shortest_end_that_no_other_type_has() =>
        Assert.That(
            Enumerable.Range(0, 4).Select(names.Of),
            Is.EqualTo(new[] { "Ui", "Sample.Data", "Feature", "Other.Data" }));

    [Test]
    public void Two_types_with_one_full_name_get_their_assembly() {
        var same = new DataNames([Type("Sample.Ui", "A"), Type("Sample.Ui", "B")], _ => false);

        Assert.That(new[] { same.Of(0), same.Of(1) }, Is.EqualTo(new[] { "Sample.Ui@A", "Sample.Ui@B" }));
    }

    [TestCase("Sample.A B")]
    [TestCase("Sample.A'B")]
    public void A_type_name_with_a_space_or_a_quote_has_no_text_form(string name) {
        var data = Samples.LayersData with { Types = [Type(name), .. Samples.LayersData.Types.Skip(1)] };

        Assert.That(() => DefinitionForm.Stored(data, tags), Throws.TypeOf<FormatException>());
    }

    static DataType Type(string name, string assembly = "Sample") => new(name, assembly, OptionTags.Set());
}
