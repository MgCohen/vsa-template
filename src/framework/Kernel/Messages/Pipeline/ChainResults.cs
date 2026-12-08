namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

static class ChainResults {
    internal const string NoValueCode = "message.no_value";

    internal static Result<TResponse> Combine<TResponse>(Chain chain, Envelope?[] envelopes, Type message) {
        var ran = envelopes.OfType<Envelope>().ToList();
        if (ran.Find(e => e.Error is not null) is { } failed) {
            return ((Result<TResponse>)failed.Error!).On(failed);
        }
        for (var i = 0; i < envelopes.Length; i++) {
            if (chain.Order[i].Single && envelopes[i] is { } single) {
                return single.EndedRun && single.Result is not Result<TResponse>
                    ? new Error(NoValueCode,
                        $"{message.FullName} returns {typeof(TResponse).Name}, and a step ended its run with EndRun(), "
                        + "so the publish has no value. To stop a message with a value, use Reject(error).")
                    : EnvelopeResults.Of<TResponse>(single);
            }
        }
        if (Unit.Value is TResponse unit) {
            Result<TResponse> done = unit;
            return ran.Count > 0 ? done.On(ran[0]) : done;
        }
        return new Error(NoValueCode,
            $"{message.FullName} returns {typeof(TResponse).Name}, and no pipeline with one handler ran it, "
            + "so the publish has no value. Add a pipeline with SingleHandler() for its message kind, and a handler.");
    }
}
