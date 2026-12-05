namespace TagTests;

using Umpire.Architecture;
using static TagTests.SampleTags;

public sealed class TagTypesTests {
    static readonly TagTypes types = TagTypes.Of(typeof(SampleTags).GetNestedTypes());

    [TestCase("sealed")]
    [TestCase("feature:billing")]
    [TestCase("gate:open")]
    [TestCase("reach:with-children")]
    [TestCase("kind:interface")]
    [TestCase("self")]
    public void A_tag_name_reads_and_writes_back_the_same_text(string text) {
        Assert.That(types.Name(types.Parse(text)), Is.EqualTo(text));
    }

    [Test]
    public void A_flag_reads_as_its_record() {
        Assert.Multiple(() => {
            Assert.That(types.Parse("sealed"), Is.EqualTo(new Sealed()));
            Assert.That(types.Parse("feature:auth"), Is.EqualTo(new Auth()));
        });
    }

    [Test]
    public void A_key_value_reads_as_the_static_instance() {
        Assert.Multiple(() => {
            Assert.That(types.Parse("gate:open"), Is.SameAs(Gate.Open));
            Assert.That(types.Parse("reach:self"), Is.SameAs(Reach.Self));
        });
    }

    [Test]
    public void A_data_tag_reads_its_quoted_values_with_the_quote_escape() {
        var tag = (Mutable)types.Parse(@"mutable:members:'Names':'It\'s'");

        Assert.Multiple(() => {
            Assert.That(tag.Members, Is.EqualTo(new[] { "Names", "It's" }));
            Assert.That(types.Name(tag), Is.EqualTo(@"mutable:members:'Names':'It\'s'"));
        });
    }

    [Test]
    public void A_quoted_value_can_hold_a_colon() {
        var tag = (Mutable)types.Parse("mutable:members:'a:b'");

        Assert.That(tag.Members, Is.EqualTo(new[] { "a:b" }));
    }

    [Test]
    public void Write_gives_one_text_for_each_tag() {
        var texts = types.Write([new Sealed(), Gate.Closed, new Mutable(["Ids"])]);

        Assert.That(texts, Is.EqualTo(new[] { "sealed", "gate:closed", "mutable:members:'Ids'" }));
    }

    [Test]
    public void Read_gives_the_tags_of_the_family() {
        var read = types.Read<PartTag>(["required", "gate:open", "self"]);

        Assert.Multiple(() => {
            Assert.That(read.Errors, Is.Empty);
            Assert.That(read.Tags, Is.EquivalentTo(new PartTag[] { new Required(), Gate.Open, new Self() }));
        });
    }

    [Test]
    public void Read_gives_all_errors_and_keeps_the_good_tags() {
        var read = types.Read<UseTag>(["self", "nothing", "sealed", "mutable:members:'x"]);

        Assert.Multiple(() => {
            Assert.That(read.Tags, Is.EquivalentTo(new UseTag[] { new Self() }));
            Assert.That(read.Errors.Select(e => e.Kind), Is.EqualTo(new[] {
                TagReadErrorKind.Unknown, TagReadErrorKind.WrongFamily, TagReadErrorKind.BadData,
            }));
            var texts = new[] { "nothing", "sealed", "mutable:members:'x" };
            Assert.That(read.Errors.Select(e => e.Text), Is.EqualTo(texts));
        });
    }

    [TestCase("mutable:members:Names")]
    [TestCase("mutable:names:'x'")]
    [TestCase("mutable")]
    [TestCase("sealed:extra")]
    [TestCase("mutable:members:'a':members:'b'")]
    public void A_tag_with_bad_data_gives_a_bad_data_error(string text) {
        var error = types.Read<TypeTag>([text]).Errors.Single();

        Assert.That(error.Kind, Is.EqualTo(TagReadErrorKind.BadData));
    }

    [Test]
    public void Parse_throws_a_format_exception_for_an_unknown_tag() {
        Assert.Throws<FormatException>(() => types.Parse("'sealed'"));
    }

    [Test]
    public void Name_throws_for_a_tag_that_is_not_in_the_scan() {
        Assert.Throws<ArgumentException>(() => types.Name(new BadTags.Clash.Sealed()));
    }

    [Test]
    public void The_scan_refuses_two_tags_with_one_name() {
        Assert.That(Problems(typeof(Sealed), typeof(BadTags.Clash.Sealed)), Has.Some.Contains("have one name, sealed"));
    }

    [Test]
    public void The_scan_refuses_an_ITag_that_is_not_a_Tag_record() {
        Assert.That(Problems(typeof(BadTags.Plain)), Has.Some.Contains("is not a Tag record"));
    }

    [Test]
    public void The_scan_refuses_a_tag_under_two_keys() {
        Assert.That(Problems(typeof(BadTags.Outer), typeof(BadTags.Inner), typeof(BadTags.Deep)),
            Has.Some.Contains("is under two keys"));
    }

    [Test]
    public void The_scan_refuses_a_field_with_no_file_form() {
        Assert.That(Problems(typeof(BadTags.Weight)), Has.Some.Contains("has no file form"));
    }

    [Test]
    public void The_scan_refuses_two_instances_of_one_type() {
        Assert.That(Problems(typeof(BadTags.Size)), Has.Some.Contains("have one type"));
    }

    [Test]
    public void The_scan_refuses_a_concrete_tag_as_a_base() {
        Assert.That(Problems(typeof(BadTags.Red), typeof(BadTags.DarkRed)), Has.Some.Contains("must be abstract"));
    }

    [Test]
    public void A_constructor_error_is_a_bad_data_error() {
        var checkedTypes = TagTypes.Of([typeof(BadTags.Checked)]);

        var error = checkedTypes.Read<TypeTag>(["checked:name:''"]).Errors.Single();

        Assert.That(error.Kind, Is.EqualTo(TagReadErrorKind.BadData));
    }

    [Test]
    public void Scan_throws_with_all_problems() {
        var error = Assert.Throws<InvalidOperationException>(() => TagTypes.Scan([typeof(BadTags).Assembly]))!;

        Assert.Multiple(() => {
            Assert.That(error.Message, Does.Contain("is not a Tag record"));
            Assert.That(error.Message, Does.Contain("has no file form"));
        });
    }

    static List<string> Problems(params Type[] types) {
        var scan = new TagScan();
        scan.Read(types);
        return scan.Problems;
    }
}
