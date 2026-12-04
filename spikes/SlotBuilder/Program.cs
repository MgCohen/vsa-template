using SlotSpike;
using SlotSpike.Outside;

Show("1. Defaults only", new SentenceBuilder());
Show("2. Slot methods", new SentenceBuilder().Greet("Hi").To("Ana").To("Bob"));
Show("3. Single slot replaces", new SentenceBuilder().End("?").End("!!!").To("Ana"));
Show("4. Custom slot D from outside", new SentenceBuilder().WithNotes().To("Ana").Note("and friends").To("Bob"));
Show("5. No slot methods", new SentenceBuilder()
    .Add<GreetingSlot, Greeting>(new Greeting("Hey"))
    .Add<NameSlot, Name>(new Name("Ana"))
    .Add<MarkSlot, Mark>(new Mark(".")));
#if BAD
new SentenceBuilder().Add<GreetingSlot, Name>(new Name("Ana"));
#endif

static void Show(string title, SentenceBuilder builder) => Console.WriteLine($"{title,-32} {builder.Build()}");
