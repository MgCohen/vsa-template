namespace Baseline;

public sealed class PingPresenter(Bus bus) : IEventHandler<Ponged> {
    public List<string> Pongs { get; } = [];
    public List<string> Trace { get; } = [];

    public async Task PingAsync(string text) {
        await bus.Send<Ping, PingResponse>(new Ping(text));
        Trace.Add("response");
    }

    public Task Handle(Ponged e) {
        Trace.Add("event");
        Pongs.Add(e.Text);
        return Task.CompletedTask;
    }
}

public sealed class FooTally {
    public int Count { get; set; }
}

public sealed class Foo<T>(FooTally tally) : IEventHandler<T> {
    public Task Handle(T e) {
        tally.Count++;
        return Task.CompletedTask;
    }
}
