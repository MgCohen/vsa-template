namespace Engine.Tests;

using System.Text.Json;
using Facts.Infrastructure.Json;
using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class NodeConverterTests {
    [Test]
    public void A_node_with_no_data_is_a_word_and_a_node_with_data_is_an_object() {
        IVerb verb = new CountVerb(
            CountVerb.Count, 2, OptionTags.Set([Umpire.Architecture.Depth.Self]), [new Limit(Limit.AtLeast, 1)]);

        var text = JsonFiles.Default.Write(verb);
        var read = JsonFiles.Default.Read<IVerb>(text);

        Assert.Multiple(() => {
            Assert.That(text, Does.Contain("\"type\": \"count\"").And.Contain("\"depth:self\""));
            Assert.That(text, Does.Contain("\"type\": \"atLeast\""));
            Assert.That(read, Is.InstanceOf<CountVerb>());
            Assert.That(JsonFiles.Default.Write(read), Is.EqualTo(text));
        });
    }

    [Test]
    public void A_missing_list_reads_as_an_empty_list() {
        var read = JsonFiles.Default.Read<IVerb>("{\"type\":\"count\",\"concept\":2}");

        Assert.That(read, Is.InstanceOf<CountVerb>().With.Property(nameof(CountVerb.Limits)).Empty);
    }

    [TestCase("\"never\"")]
    [TestCase("{\"type\":\"count\",\"piece\":2}")]
    [TestCase("{\"type\":\"atLeast\"}")]
    [TestCase("{\"type\":\"count\"}")]
    [TestCase("{\"type\":\"count\",\"concept\":2,\"concept\":3}")]
    [TestCase("{\"concept\":2}")]
    [TestCase("true")]
    public void A_text_that_is_not_a_known_tag_is_an_error(string text) =>
        Assert.Throws<JsonException>(() => JsonFiles.Default.Read<IVerb>(text));

    [Test]
    public void A_field_key_is_the_written_name_of_the_naming_policy() =>
        Assert.That(NodeConverter.KeyOf("IDs", Umpire.Serialization.SerializerJson.WriteOptions), Is.EqualTo("iDs"));
}
