namespace Baseline;

public sealed record Ping(string Text) : IRequest<PingResponse>;

public sealed record PingResponse(Guid Id);

public sealed record Ponged(Guid Id, string Text);

public sealed class PingHandler(Bus bus) : IRequestHandler<Ping, PingResponse> {
    public async Task<PingResponse> Handle(Ping request) {
        var id = Guid.NewGuid();
        await bus.Publish(new Ponged(id, request.Text));
        return new PingResponse(id);
    }
}
