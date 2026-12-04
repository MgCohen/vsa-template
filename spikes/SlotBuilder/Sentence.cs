namespace SlotSpike;

public sealed class Sentence {
    public List<string> Parts { get; } = [];

    public override string ToString() => string.Join(" ", Parts);
}

public sealed record Greeting(string Text);
public sealed record Name(string Text);
public sealed record Mark(string Text);

public sealed record GreetingSlot() : Slot<Greeting>(Order: 100, Count.One);
public sealed record NameSlot() : Slot<Name>(Order: 200);
public sealed record MarkSlot() : Slot<Mark>(Order: 300, Count.One);

public sealed class SentenceBuilder : SlotBuilder<SentenceBuilder, Sentence> {
    protected override void Define() {
        WithSlot<GreetingSlot, Greeting>((sentence, greeting) => sentence.Parts.Add(greeting.Text), new Greeting("Hello"));
        WithSlot<NameSlot, Name>((sentence, name) => sentence.Parts.Add(name.Text));
        WithSlot<MarkSlot, Mark>((sentence, mark) => sentence.Parts.Add(mark.Text), new Mark("!"));
    }

    public SentenceBuilder Greet(string text) => Add<GreetingSlot, Greeting>(new Greeting(text));

    public SentenceBuilder To(string name) => Add<NameSlot, Name>(new Name(name));

    public SentenceBuilder End(string mark) => Add<MarkSlot, Mark>(new Mark(mark));
}
