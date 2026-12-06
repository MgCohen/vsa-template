namespace TagTests;

using Umpire.Architecture;
using static TagTests.SampleTags;

public sealed class TagSetOptionsTests {
    static readonly TagSetOptions<UseTag> oneReach = new TagSetOptions<UseTag>().One<Reach>();

    [Test]
    public void A_set_with_no_options_takes_two_values_of_one_key_and_has_no_error() {
        var tags = new TagSet<UseTag>(tags: Reach.Self & Reach.WithChildren);

        Assert.Multiple(() => {
            Assert.That(tags.Count, Is.EqualTo(2));
            Assert.That(tags.Validate(), Is.Empty);
        });
    }

    [Test]
    public void One_gives_a_duplicate_error_for_two_values_of_the_key() {
        var tags = new TagSet<UseTag>(oneReach, Reach.Self & Reach.WithChildren);

        var error = tags.Validate().Single();

        Assert.Multiple(() => {
            Assert.That(error.Kind, Is.EqualTo(TagErrorKind.Duplicate));
            Assert.That(error.Key, Is.EqualTo(typeof(Reach)));
            Assert.That(error.Tags, Is.EqualTo(new ITag[] { Reach.Self, Reach.WithChildren }));
        });
    }

    [Test]
    public void One_gives_no_error_for_one_value_and_for_other_keys() {
        var tags = new TagSet<UseTag>(oneReach, Reach.Self & Gate.Open & new Self());

        Assert.That(tags.Validate(), Is.Empty);
    }

    [Test]
    public void Replace_keeps_only_the_last_value_of_a_one_key() {
        var options = oneReach with { OnConflict = TagConflict.Replace };

        var tags = new TagSet<UseTag>(options).Add(Reach.Self).Add(Gate.Open).Add(Reach.WithChildren);

        Assert.Multiple(() => {
            Assert.That(tags, Is.EqualTo(new UseTag[] { Gate.Open, Reach.WithChildren }));
            Assert.That(tags.Validate(), Is.Empty);
        });
    }

    [Test]
    public void Replace_keeps_one_copy_of_an_equal_tag() {
        var tags = new TagSet<UseTag>(oneReach with { OnConflict = TagConflict.Replace });

        tags.Add(Reach.Self).Add(Reach.WithChildren).Add(Reach.WithChildren);

        Assert.That(tags, Is.EqualTo(new UseTag[] { Reach.WithChildren }));
    }

    [Test]
    public void Replace_does_not_change_an_only_key() {
        var options = new TagSetOptions<UseTag>().Only<Gate>(Gate.Open) with { OnConflict = TagConflict.Replace };
        var tags = new TagSet<UseTag>(options);

        tags.Add(Gate.Open).Add(Gate.Closed);

        Assert.Multiple(() => {
            Assert.That(tags, Is.EqualTo(new UseTag[] { Gate.Open, Gate.Closed }));
            Assert.That(tags.Validate().Single().Kind, Is.EqualTo(TagErrorKind.NotAllowed));
        });
    }

    [Test]
    public void Only_gives_a_not_allowed_error_for_a_value_out_of_the_list() {
        var options = new TagSetOptions<SampleTypeTag>().One<Kind>().Only(Kind.Class, Kind.Struct);

        var tags = new TagSet<SampleTypeTag>(options, Kind.Interface & new Sealed());

        var error = tags.Validate().Single();

        Assert.Multiple(() => {
            Assert.That(error.Kind, Is.EqualTo(TagErrorKind.NotAllowed));
            Assert.That(error.Tags, Is.EqualTo(new ITag[] { Kind.Interface }));
        });
    }

    [Test]
    public void Only_gives_no_error_for_a_value_in_the_list() {
        var options = new TagSetOptions<SampleTypeTag>().Only(Kind.Class, Kind.Struct);

        Assert.That(new TagSet<SampleTypeTag>(options, Kind.Struct & new Sealed()).Validate(), Is.Empty);
    }

    [Test]
    public void And_keeps_the_options_of_the_set() {
        var tags = new TagSet<UseTag>(oneReach, Reach.Self) & Reach.WithChildren;

        Assert.That(tags.Validate().Single().Kind, Is.EqualTo(TagErrorKind.Duplicate));
    }

    [Test]
    public void An_error_gives_the_key_and_the_tags_as_text() {
        var tags = new TagSet<UseTag>(oneReach, Reach.Self & Reach.WithChildren);

        Assert.That(tags.Validate().Single().ToString(), Does.StartWith("duplicate: Reach ("));
    }
}
