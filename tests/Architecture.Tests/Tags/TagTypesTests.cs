namespace TagTests;

using System.Reflection;
using Umpire.Architecture;
using static TagTests.SampleTags;

public sealed class TagTypesTests {
    const BindingFlags Private = BindingFlags.NonPublic;

    static readonly TagTypes types = TagTypes.Of(typeof(SampleTags).GetNestedTypes());

    [TestCase("sealed")]
    [TestCase("billing")]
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
            Assert.That(types.Parse("auth"), Is.EqualTo(new Auth()));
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
        var error = types.Read<SampleTypeTag>([text]).Errors.Single();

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
    public void A_tag_under_two_abstract_bases_has_its_own_type_name() {
        var scanned = TagTypes.Of([typeof(SampleTags.Outer), typeof(SampleTags.Inner), typeof(SampleTags.Deep)]);

        Assert.That(scanned.Name(new SampleTags.Deep()), Is.EqualTo("deep"));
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

        var error = checkedTypes.Read<SampleTypeTag>(["checked:name:''"]).Errors.Single();

        Assert.That(error.Kind, Is.EqualTo(TagReadErrorKind.BadData));
    }

    [Test]
    public void The_scan_refuses_data_out_of_the_widest_constructor() {
        Assert.Multiple(() => {
            Assert.That(Problems(typeof(BadTags.Extra)), Has.Some.Contains("has the data Level"));
            Assert.That(Problems(typeof(BadTags.Computed)), Is.Empty);
        });
    }

    [Test]
    public void The_scan_refuses_a_field_that_can_be_null() {
        Assert.That(Problems(typeof(BadTags.Note)), Has.Some.Contains("can be null"));
    }

    [Test]
    public void The_scan_refuses_a_static_value_with_the_type_of_a_named_tag() {
        var problems = Problems(typeof(BadTags.Shape), typeof(BadTags.Round));

        Assert.That(problems, Has.Some.Contains("each name needs its own type"));
    }

    [Test]
    public void The_scan_refuses_a_tag_that_is_not_public_and_not_a_value() {
        Assert.That(Problems(typeof(BadTags.Hidden)), Has.Some.Contains("is not public"));
    }

    [Test]
    public void A_key_value_can_be_a_static_field() {
        var modes = TagTypes.Of([typeof(BadTags.Mode), .. typeof(BadTags.Mode).GetNestedTypes(Private)]);

        Assert.That(modes.Parse("mode:fast"), Is.SameAs(BadTags.Mode.Fast));
    }

    [Test]
    public void The_scan_of_a_clean_assembly_gives_the_names() {
        var assembly = UnityTagTests.Load(UnityTagTests.Tags);

        var scanned = TagTypes.Scan([assembly]);

        Assert.Multiple(() => {
            Assert.That(scanned.Name(scanned.Parse("billing")), Is.EqualTo("billing"));
            Assert.That(scanned.Name(scanned.Parse("gate:open")), Is.EqualTo("gate:open"));
        });
    }

    [TestCase("bounds:sizes:1:-2:flags:true:false:names:'a':'b'")]
    [TestCase("bounds:sizes:flags:names")]
    [TestCase("bounds:sizes:7:flags:names:'x'")]
    public void A_tag_with_list_fields_reads_and_writes_back(string text) {
        var tag = types.Parse(text);

        Assert.Multiple(() => {
            Assert.That(types.Name(tag), Is.EqualTo(text));
            Assert.That(new TagSet<SampleTypeTag>().Add((SampleTypeTag)tag).Has(types.Parse(text)), Is.True);
        });
    }

    [Test]
    public void A_list_field_reads_its_values() {
        var tag = (Bounds)types.Parse("bounds:sizes:1:-2:flags:true:names");

        Assert.Multiple(() => {
            Assert.That(tag.Sizes, Is.EqualTo(new[] { 1, -2 }));
            Assert.That(tag.Flags, Is.EqualTo(new[] { true }));
            Assert.That(tag.Names, Is.Empty);
        });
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
