namespace EngineCore.Tests;

using Umpire.Architecture;

public sealed class TraitTableTests {
    static readonly Dictionary<string, TypeTag[]> engineTags = new(StringComparer.Ordinal) {
        ["class"] = [TypeTag.Kind.Class],
        ["static class"] = [TypeTag.Kind.Class, new TypeTag.Static()],
        ["abstract class"] = [TypeTag.Kind.Class, new TypeTag.Abstract()],
        ["sealed class"] = [TypeTag.Kind.Class, new TypeTag.Sealed()],
        ["record"] = [TypeTag.Kind.Class, new TypeTag.Record()],
        ["record struct"] = [TypeTag.Kind.Struct, new TypeTag.Record(), new TypeTag.Sealed()],
        ["struct"] = [TypeTag.Kind.Struct, new TypeTag.Sealed()],
        ["enum"] = [TypeTag.Kind.Enum, new TypeTag.Sealed()],
        ["interface"] = [TypeTag.Kind.Interface, new TypeTag.Abstract()],
        ["delegate"] = [TypeTag.Kind.Delegate, new TypeTag.Sealed()],
        ["mutable class"] = [TypeTag.Kind.Class, new TypeTag.Mutable(["Count"])],
    };

    static readonly Dictionary<string, Trait> traits = new(StringComparer.Ordinal) {
        ["static"] = Trait.Static,
        ["abstract"] = Trait.Abstract,
        ["sealed"] = Trait.Sealed,
        ["record"] = Trait.Record,
        ["struct"] = Trait.Struct,
        ["interface"] = Trait.Interface,
        ["enum"] = Trait.Enum,
        ["delegate"] = Trait.Delegate,
        ["immutable"] = Trait.Immutable,
    };

    [TestCase("static", "static class")]
    [TestCase("abstract", "abstract class")]
    [TestCase("sealed", "sealed class")]
    [TestCase("record", "record", "record struct")]
    [TestCase("struct", "struct", "record struct")]
    [TestCase("interface", "interface")]
    [TestCase("enum", "enum")]
    [TestCase("delegate", "delegate")]
    public void Each_trait_fits_only_its_kinds_of_type(string trait, params string[] kinds) {
        var fits = engineTags.Where(kind => traits[trait].Terms.Fits(Tags(kind.Value))).Select(kind => kind.Key);

        Assert.That(fits, Is.EquivalentTo(kinds));
    }

    [TestCase("record or struct", "record", "record struct", "struct")]
    [TestCase("static or enum", "static class", "enum")]
    [TestCase("record and struct", "record struct")]
    [TestCase("not abstract", "class", "static class", "sealed class", "record", "record struct", "struct", "enum", "interface", "delegate", "mutable class")]
    public void An_operator_joins_the_answers_of_its_traits(string trait, params string[] kinds) {
        var joined = new Dictionary<string, Trait>(StringComparer.Ordinal) {
            ["record or struct"] = Trait.Record | Trait.Struct,
            ["static or enum"] = Trait.Static | Trait.Enum,
            ["record and struct"] = Trait.Record & Trait.Struct,
            ["not abstract"] = !Trait.Abstract,
        };

        var fits = engineTags.Where(kind => joined[trait].Terms.Fits(Tags(kind.Value))).Select(kind => kind.Key);

        Assert.That(fits, Is.EquivalentTo(kinds));
    }

    [Test]
    public void Each_kind_of_type_with_no_mutable_member_is_immutable() {
        var fits = engineTags.Where(kind => Trait.Immutable.Terms.Fits(Tags(kind.Value))).Select(kind => kind.Key);

        Assert.That(fits, Is.EquivalentTo(engineTags.Keys.Where(kind => kind != "mutable class")));
    }

    static IReadOnlyTagSet<TypeTag> Tags(TypeTag[] tags) {
        var set = new TagSet<TypeTag>();
        foreach (var tag in tags) {
            set.Add(tag);
        }
        return set.ToReadOnly();
    }
}
