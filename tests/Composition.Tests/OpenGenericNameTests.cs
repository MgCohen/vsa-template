namespace Composition.Tests;

using Umpire.Kernels;

public sealed class OpenGenericNameTests {
    [TestCase(typeof(Pair<,>), "Composition.Tests.OpenGenericNameTests.Pair<TKey, TValue>")]
    [TestCase(typeof(Outer<>.Inner), "Composition.Tests.OpenGenericNameTests.Outer<T>.Inner")]
    [TestCase(typeof(Outer<>.Deep<>), "Composition.Tests.OpenGenericNameTests.Outer<T>.Deep<TItem>")]
    public void The_name_of_an_open_type_gives_the_type_parameters_of_each_level(Type definition, string name) {
        Assert.That(OpenGenerics.NameOf(definition), Is.EqualTo(name));
    }

    [Test]
    public void The_name_of_a_type_that_is_not_generic_is_its_full_name() {
        var type = typeof(OpenGenericNameTests);

        Assert.That(OpenGenerics.NameOf(type), Is.EqualTo(type.FullName));
    }

    internal sealed class Pair<TKey, TValue>;

    internal static class Outer<T> {
        internal sealed class Inner;

        internal sealed class Deep<TItem>;
    }
}
