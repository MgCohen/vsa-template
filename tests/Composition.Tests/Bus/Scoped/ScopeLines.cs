namespace Composition.Tests.Bus.Scoped;

using Composition.Tests.Pipeline;
using Umpire.Messages.Contracts;

public sealed class ScopeLines {
    public List<string> Lines { get; } = [];
}

public abstract class LoggedReaction<TMessage>(ScopeLines lines, string line) : ITestReaction<TMessage> where TMessage : class, IMessage {
    public virtual int Priority => 0;

    public virtual Task<Result> HandleAsync(IEnvelope<TMessage> envelope) {
        lines.Lines.Add(line);
        return Task.FromResult(Result.Success);
    }
}

public abstract class LoggedFailure<TMessage>(ScopeLines lines, string line, string code) : ITestReaction<TMessage>
    where TMessage : class, IMessage {
    public Task<Result> HandleAsync(IEnvelope<TMessage> envelope) {
        lines.Lines.Add(line);
        return Task.FromResult<Result>(new Error(code, "The reaction fails."));
    }
}

public static class OutcomeText {
    public static string Of(IMessageResult outcome) => outcome.IsSuccess ? "Success" : outcome.Error!.Code;
}
