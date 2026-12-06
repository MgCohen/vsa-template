namespace TagTests;

using Umpire.Architecture;
using static TagTests.SampleTags;

public sealed class TagSetTests {
    [Test]
    public void Two_tags_of_one_family_give_a_set_of_that_family() {
        TagSet<SampleTypeTag> tags = new Sealed() & new Billing();

        Assert.That(tags, Is.EqualTo(new SampleTypeTag[] { new Sealed(), new Billing() }));
    }

    [Test]
    public void A_parameter_of_a_family_set_takes_two_tags_of_the_family() {
        Assert.That(Count(new Self() & Gate.Open), Is.EqualTo(2));
    }

    [Test]
    public void An_and_of_type_tags_is_a_set_of_type_tags() {
        TagSet<TypeTag> tags = new TypeTag.Sealed() & TypeTag.Kind.Class;

        Assert.That(tags.Has<TypeTag.Sealed>() && tags.Has(TypeTag.Kind.Class), Is.True);
    }

    [Test]
    public void A_set_of_a_nested_family_is_a_read_only_set_of_its_parent_family() {
        TagSet<UseTag> uses = new Self() & Gate.Open;

        IReadOnlyTagSet<PartTag> parts = uses;

        Assert.That(parts.Has(Gate.Open), Is.True);
    }

    [Test]
    public void Two_tags_give_a_set_of_tags() {
        var tags = new Sealed() & new Billing();

        Assert.That(tags, Is.TypeOf<TagSet<Tag>>());
    }

    [Test]
    public void And_with_a_set_gives_a_new_set_and_does_not_change_the_old_set() {
        TagSet<SampleTypeTag> first = new Sealed();

        var second = first & new Billing();

        Assert.Multiple(() => {
            Assert.That(first.Count, Is.EqualTo(1));
            Assert.That(second.Count, Is.EqualTo(2));
        });
    }

    [Test]
    public void An_equal_tag_is_in_the_set_one_time() {
        var tags = new TagSet<SampleTypeTag>().Add(new Sealed()).Add(new Sealed());

        Assert.That(tags.Count, Is.EqualTo(1));
    }

    [Test]
    public void Has_finds_a_tag_type_a_key_an_instance_and_a_value() {
        TagSet<UseTag> tags = new Self() & Gate.Open;

        Assert.Multiple(() => {
            Assert.That(tags.Has<Self>(), Is.True);
            Assert.That(tags.Has<Gate>(), Is.True);
            Assert.That(tags.Has(Gate.Open), Is.True);
            Assert.That(tags.Has(Gate.Closed), Is.False);
            Assert.That(tags.Has(new Self()), Is.True);
        });
    }

    [Test]
    public void All_gives_each_value_of_a_key_and_Find_gives_the_first() {
        TagSet<SampleTypeTag> tags = new Billing() & new Sealed() & new Auth();

        Assert.Multiple(() => {
            Assert.That(tags.All<Feature>(), Is.EqualTo(new Feature[] { new Billing(), new Auth() }));
            Assert.That(tags.Find<Feature>(), Is.EqualTo(new Billing()));
            Assert.That(tags.Find<Mutable>(), Is.Null);
        });
    }

    [Test]
    public void A_tag_with_data_is_equal_by_value() {
        var tags = new TagSet<SampleTypeTag>().Add(new Mutable(["Names"])).Add(new Mutable(["Names"]));

        Assert.Multiple(() => {
            Assert.That(tags.Count, Is.EqualTo(1));
            Assert.That(tags.Has(new Mutable(["Names"])), Is.True);
            Assert.That(tags.ToReadOnly().Has(new Mutable(["Names"])), Is.True);
            Assert.That(tags.Has(new Mutable(["Ids"])), Is.False);
        });
    }

    [Test]
    public void Remove_removes_each_value_of_a_key() {
        TagSet<SampleTypeTag> tags = new Billing() & new Sealed() & new Auth();

        tags.Remove<Feature>();

        Assert.That(tags, Is.EqualTo(new SampleTypeTag[] { new Sealed() }));
    }

    [Test]
    public void A_read_only_copy_does_not_change_when_the_set_changes() {
        TagSet<SampleTypeTag> tags = new Sealed();

        var copy = tags.ToReadOnly();
        tags.Add(new Billing());

        Assert.Multiple(() => {
            Assert.That(copy.Count, Is.EqualTo(1));
            Assert.That(copy, Is.Not.InstanceOf<TagSet<SampleTypeTag>>());
        });
    }

    [Test]
    public void A_set_of_tags_converts_to_a_family_set() {
        var tags = new Sealed() & new Billing();

        TagSet<SampleTypeTag> typed = tags;

        Assert.That(typed.Has<Billing>(), Is.True);
    }

    [Test]
    public void A_set_of_tags_with_a_tag_of_another_family_does_not_convert() {
        var tags = new Sealed() & new Required();

        Assert.That(() => Typed(tags), Throws.TypeOf<InvalidCastException>());
    }

    static int Count(TagSet<UseTag> tags) => tags.Count;

    static TagSet<SampleTypeTag> Typed(TagSet<Tag> tags) => tags;
}
