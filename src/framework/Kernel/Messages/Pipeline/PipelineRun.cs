namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

sealed class PipelineRun(Pipeline pipeline, MessageRoute route, IReadOnlyList<RouteHandler> handlers, bool alone, bool first) {
    internal const string NoHandlerCode = "message.no_handler";

    internal async Task ExecuteAsync(Envelope envelope) {
        CurrentEnvelope.Value = envelope;
        envelope.State = EnvelopeState.Running;
        var fault = new FirstFault(envelope);
        var scope = pipeline.Definition.TriggerScope;
        var wide = RunBehaviours.At(route, envelope, scope,
            at => at == TriggerScope.EachPipeline || (alone && at == TriggerScope.EachPublish));
        var narrow = RunBehaviours.At(route, envelope, scope, at => at == TriggerScope.EachHandler);
        try {
            await UntilHandledAsync(envelope, wide, narrow, fault);
        } catch (Exception e) {
            fault.Add(e);
        }
        envelope.Stage = EnvelopeStage.AfterHooks;
        await EachAfterAsync(wide.AfterHooks, envelope, fault);
        envelope.Stage = EnvelopeStage.AfterSteps;
        await EachAfterAsync(Steps<IAfterCall>(route.AfterSteps, envelope), envelope, fault);
        envelope.Stage = EnvelopeStage.Done;
        fault.ThrowIfAny();
    }

    async Task UntilHandledAsync(Envelope envelope, RunBehaviours wide, RunBehaviours narrow, FirstFault fault) {
        envelope.Stage = EnvelopeStage.BeforeSteps;
        if (!await BeforeAsync(Steps<IBeforeCall>(route.BeforeValidationSteps, envelope), envelope)) {
            return;
        }
        envelope.Stage = EnvelopeStage.Validate;
        if (!Passes(wide.Validators, envelope)) {
            return;
        }
        envelope.Stage = EnvelopeStage.BeforeSteps;
        if (!await BeforeAsync(Steps<IBeforeCall>(route.BeforeSteps, envelope), envelope)) {
            return;
        }
        envelope.Stage = EnvelopeStage.BeforeHooks;
        if (!await BeforeAsync(wide.BeforeHooks, envelope)) {
            return;
        }
        if (await HandleAsync(envelope, narrow, fault) is { } outcome) {
            envelope.Accept(outcome);
        }
    }

    internal static bool Passes(IEnumerable<IValidation> validators, Envelope envelope) {
        foreach (var validator in validators) {
            if (validator.Validate(envelope) is { } error) {
                envelope.Reject(error);
                return false;
            }
            if (envelope.EndedRun) {
                return false;
            }
        }
        return true;
    }

    internal static async Task<bool> BeforeAsync(IEnumerable<IBeforeCall> calls, Envelope envelope) {
        foreach (var call in calls) {
            var message = await call.CallAsync(envelope);
            if (envelope.State == EnvelopeState.Rejected || envelope.EndedRun) {
                return false;
            }
            envelope.Replace(message);
        }
        return true;
    }

    async Task<IMessageResult?> HandleAsync(Envelope envelope, RunBehaviours narrow, FirstFault fault) {
        var type = envelope.Message.GetType();
        var hasResponse = EnvelopeResults.HasResponse(type);
        IMessageResult? response = null;
        var result = EnvelopeResults.Done(type);
        foreach (var handler in ByPriority(envelope)) {
            var handled = await AroundAsync(handler, envelope, narrow, fault, hasResponse);
            if (handled is null) {
                return null;
            }
            if (hasResponse && MessageTypes.IsResponderOf(handler.Route)) {
                response = handled;
            } else if (!handled.IsSuccess && result.IsSuccess) {
                result = EnvelopeResults.Failed(type, handled.Error!);
            }
        }
        return response ?? result;
    }

    IEnumerable<PlacedHandler> ByPriority(Envelope envelope) =>
        RunBehaviours.HighestFirst(handlers.Select(h => PlacedHandler.Of(h, envelope)));

    async Task<IMessageResult?> AroundAsync(
        PlacedHandler handler, Envelope envelope, RunBehaviours narrow, FirstFault fault, bool hasResponse) {
        IMessageResult? handled = null;
        try {
            envelope.Stage = EnvelopeStage.Validate;
            if (Passes(narrow.Validators, envelope)) {
                envelope.Stage = EnvelopeStage.BeforeHooks;
                if (await BeforeAsync(narrow.BeforeHooks, envelope)) {
                    envelope.Stage = EnvelopeStage.Handle;
                    handled = hasResponse && MessageTypes.IsResponderOf(handler.Route)
                        ? await pipeline.CallAsync(handler.Route, handler.Resolved, envelope)
                        : await OneOfManyAsync(handler, envelope);
                    if (narrow.AfterHooks.Count > 0) {
                        envelope.Accept(handled);
                    }
                }
            }
        } catch (Exception e) {
            fault.Add(e);
        }
        if (narrow.AfterHooks.Count > 0) {
            envelope.Stage = EnvelopeStage.AfterHooks;
            await EachAfterAsync(narrow.AfterHooks, envelope, fault);
        }
        return envelope.State is EnvelopeState.Rejected or EnvelopeState.Faulted || envelope.EndedRun ? null : handled;
    }

    async Task<IMessageResult> OneOfManyAsync(PlacedHandler handler, Envelope envelope) {
        try {
            return await pipeline.CallAsync(handler.Route, handler.Resolved, envelope);
        } catch (Exception e)
            when (e is not OperationCanceledException || !envelope.Cancellation.IsCancellationRequested) {
            envelope.AddHandlerException(e);
            return EnvelopeResults.Failed(
                envelope.Message.GetType(), new Error(EnvelopeResults.FaultCode, $"{handler.Route.Handler.Name} failed: {e.Message}"));
        }
    }

    internal static async Task EachAfterAsync(IEnumerable<IAfterCall> calls, Envelope envelope, FirstFault fault) {
        foreach (var call in calls) {
            try {
                await call.CallAsync(envelope);
            } catch (Exception e) {
                fault.Add(e);
            }
        }
    }

    List<T> Steps<T>(IReadOnlyList<Type> types, Envelope envelope) =>
        [.. types.Where(type => first || !pipeline.Definition.AddedSteps.Contains(type))
            .Select(type => RunBehaviours.Resolve<T>(type, envelope))];
}
