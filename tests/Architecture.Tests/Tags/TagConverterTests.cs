namespace TagTests;

using System.Text.Encodings.Web;
using System.Text.Json;
using Facts.Infrastructure.Json;
using Umpire.Architecture;
using static TagTests.SampleTags;

public sealed class TagConverterTests {
    static readonly JsonSerializerOptions options = new() {
        Converters = { new TagConverter(TagTypes.Of(typeof(SampleTags).GetNestedTypes())) },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    [Test]
    public void A_tag_is_one_JSON_string_with_its_tag_name() {
        ITag[] tags = [new Sealed(), Gate.Open, new Mutable(["It's"])];

        var json = JsonSerializer.Serialize(tags, options);

        Assert.That(
            JsonSerializer.Deserialize<string[]>(json),
            Is.EqualTo(new[] { "sealed", "gate:open", @"mutable:members:'It\'s'" }));
        var read = JsonSerializer.Deserialize<ITag[]>(json, options);
        Assert.That(JsonSerializer.Serialize(read, options), Is.EqualTo(json));
    }

    [TestCase("\"no-such-tag\"")]
    [TestCase("\"mutable:members:'open\"")]
    [TestCase("true")]
    public void A_JSON_value_that_is_not_a_known_tag_is_an_error(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ITag>(json, options));
}
