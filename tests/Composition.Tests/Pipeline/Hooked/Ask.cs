namespace Composition.Tests.Pipeline.Hooked;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Requests;

public sealed record Ask(string Text) : IRequest<Answer>;

public sealed record Answer(string Text) : IResponse;

public sealed class AskHandler(HookLog log) : RequestHandler<Ask, Answer> {
    public override Task<Result<Answer>> HandleAsync(IEnvelope<Ask> envelope) {
        log.Lines.Add($"handle:{envelope.Message.Text}");
        return Task.FromResult<Result<Answer>>(new Answer(envelope.Message.Text));
    }
}

public sealed class BeforeAskHook(HookLog log) : BeforeHook<Ask> {
    public override Task<Ask> BeforeAsync(IEnvelope<Ask> envelope) {
        log.Lines.Add("before:Ask");
        return Task.FromResult(envelope.Message with { Text = envelope.Message.Text + "!" });
    }
}

public sealed class AfterAskHook(HookLog log) : AfterHook<Ask, Answer> {
    public override Task AfterAsync(IEnvelope<Ask> envelope, Result<Answer> outcome) {
        log.Lines.Add($"after:Ask:{outcome.Value?.Text}");
        return Task.CompletedTask;
    }
}

public sealed record Unanswered : IRequest<Answer>;

public sealed class AfterUnansweredHook(HookLog log) : AfterHook<Unanswered, Answer> {
    public override Task AfterAsync(IEnvelope<Unanswered> envelope, Result<Answer> outcome) {
        log.Lines.Add($"after:Unanswered:{outcome.Error?.Code}");
        return Task.CompletedTask;
    }
}
