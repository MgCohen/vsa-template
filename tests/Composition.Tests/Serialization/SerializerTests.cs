namespace Composition.Tests.Serialization;

using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Serialization;

public sealed class SerializerTests {
    static readonly AppTypes appTypes = new(appAssembly: typeof(SerializerTests).Assembly);

    [Test]
    public void A_concrete_type_binds_text_values() {
        var order = Serializer().FromJson<Order>("""{"count": "2", "loud": "true", "size": "large"}""");

        Assert.That(order.Value, Is.EqualTo(new Order(2, true, Size.Large)));
    }

    [TestCase("shop/buy")]
    [TestCase("buy")]
    public void A_key_finds_the_type_of_a_base(string key) {
        var message = Serializer().FromJson<IMessage>(new Serialized(key, """{"count": 3}"""));

        Assert.That(message.Value, Is.EqualTo(new BuyMessage(3)));
    }

    [Test]
    public void An_unknown_key_is_not_found() {
        var message = Serializer().FromJson<IMessage>(new Serialized("shop/sell", null));

        Assert.That(message.Error?.Code, Is.EqualTo("message.not_found"));
    }

    [Test]
    public void Two_types_with_one_key_are_ambiguous() {
        var message = Serializer().FromJson<IMessage>(new Serialized("pay", null));

        Assert.That(message.Error?.Code, Is.EqualTo("message.ambiguous"));
    }

    [TestCase("""{"loud": true}""")]
    [TestCase("""{"count": "many"}""")]
    public void A_missing_or_bad_value_is_not_valid(string json) {
        var order = Serializer().FromJson<Order>(json);

        Assert.That(order.Error?.Code, Is.EqualTo("value.not_valid"));
    }

    [Test]
    public void A_converter_changes_a_step() {
        var serializer = new Serializer(appTypes, [new MoneyConverter()], [new JsonFormat()]);

        var money = serializer.FromJson<Money>("12.50 EUR");

        Assert.That(money.Value, Is.EqualTo(new Money(12.50m, "EUR")));
    }

    static ISerializer Serializer() =>
        new ServiceCollection().AddSingleton(appTypes).AddSerializer(appTypes).BuildServiceProvider()
            .GetRequiredService<ISerializer>();

    public enum Size {
        Small,
        Large,
    }

    public interface IMessage;

    public sealed record Order(int Count, bool Loud = false, Size Size = Size.Small);

    public sealed record BuyMessage(int Count) : IMessage {
        public static string Group => "shop";
    }

    public sealed record PayMessage : IMessage {
        public static string Group => "shop";
    }

    public sealed record OtherPayMessage : IMessage {
        public static string Name => "pay";
    }

    public sealed record Money(decimal Amount, string Currency);

    sealed class MoneyConverter : Converter<Money> {
        protected override Result<JsonNode> GetValues(Type type, SerializerContext context) {
            var parts = ((string)context.Content!).Split(' ');
            return new JsonObject {
                ["amount"] = decimal.Parse(parts[0], CultureInfo.InvariantCulture),
                ["currency"] = parts[1],
            };
        }
    }
}
