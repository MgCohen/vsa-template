namespace TagTests;

using Umpire.Architecture;
using static TagTests.SampleTags;

public sealed class TagTextTests {
    static readonly TagEntry mutable = Entry(typeof(Mutable), "mutable");

    [TestCase("TypeKind", "type-kind")]
    [TestCase("WithChildren", "with-children")]
    [TestCase("HTTPGate", "http-gate")]
    [TestCase("Sealed", "sealed")]
    [TestCase("Tag`1", "tag")]
    public void A_type_name_becomes_a_kebab_case_name(string name, string expected) {
        Assert.That(TagNames.Of(name), Is.EqualTo(expected));
    }

    [Test]
    public void Split_cuts_at_each_colon_out_of_quotes() {
        var tokens = TagText.Split(@"mutable:members:'a:b':'It\'s'");

        Assert.That(tokens, Is.EqualTo(new[] {
            new TagText.Token("mutable", false),
            new TagText.Token("members", false),
            new TagText.Token("a:b", true),
            new TagText.Token("It's", true),
        }));
    }

    [TestCase("It's")]
    [TestCase(@"a\")]
    [TestCase(@"\'")]
    [TestCase(@"a\\b:c")]
    public void A_text_value_reads_back_the_same_text(string text) {
        var token = TagText.Split(TagText.Write(text)).Single();

        Assert.That(TagText.Read(token, typeof(string)), Is.EqualTo(text));
    }

    [Test]
    public void Write_throws_for_a_null_value() {
        Assert.Throws<FormatException>(() => TagText.Write(null));
    }

    [Test]
    public void Split_throws_for_a_quote_that_is_not_closed() {
        Assert.Throws<FormatException>(() => TagText.Split("mutable:members:'a"));
    }

    [TestCase("It's", @"'It\'s'")]
    [TestCase(@"a\", @"'a\\'")]
    [TestCase(true, "true")]
    [TestCase(42, "42")]
    public void Write_gives_the_file_form_of_a_value(object value, string expected) {
        Assert.That(TagText.Write(value), Is.EqualTo(expected));
    }

    [Test]
    public void Read_gives_the_value_of_the_type() {
        Assert.Multiple(() => {
            Assert.That(TagText.Read(new TagText.Token("x", true), typeof(string)), Is.EqualTo("x"));
            Assert.That(TagText.Read(new TagText.Token("false", false), typeof(bool)), Is.EqualTo(false));
            Assert.That(TagText.Read(new TagText.Token("-7", false), typeof(int)), Is.EqualTo(-7));
        });
    }

    [TestCase("x", false, typeof(string))]
    [TestCase("true", true, typeof(bool))]
    [TestCase("yes", false, typeof(bool))]
    [TestCase("1.5", false, typeof(int))]
    public void Read_throws_for_a_value_with_the_wrong_form(string text, bool quoted, Type type) {
        Assert.Throws<FormatException>(() => TagText.Read(new TagText.Token(text, quoted), type));
    }

    [Test]
    public void An_entry_makes_and_writes_a_tag_with_data() {
        var tag = (Mutable)mutable.Make(TagText.Split("members:'Names':'Ids'"));

        Assert.Multiple(() => {
            Assert.That(tag.Members, Is.EqualTo(new[] { "Names", "Ids" }));
            Assert.That(mutable.Write(tag), Is.EqualTo("mutable:members:'Names':'Ids'"));
        });
    }

    [TestCase("")]
    [TestCase("names:'x'")]
    [TestCase("members:'a':members:'b'")]
    public void An_entry_throws_for_bad_fields(string rest) {
        var tokens = rest.Length == 0 ? [] : TagText.Split(rest);

        Assert.Throws<FormatException>(() => mutable.Make(tokens));
    }

    [TestCase(typeof(BadTags.Weight))]
    [TestCase(typeof(BadTags.Unique))]
    public void A_field_with_no_file_form_has_no_form(Type type) {
        var parameter = type.GetConstructors()[0].GetParameters()[0];

        Assert.That(TagField.Of(type, parameter).HasForm, Is.False);
    }

    static TagEntry Entry(Type type, string name) {
        var constructor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
        var fields = constructor.GetParameters().Select(p => TagField.Of(type, p)).ToList();
        return new TagEntry(name, type, null, constructor, fields);
    }
}
