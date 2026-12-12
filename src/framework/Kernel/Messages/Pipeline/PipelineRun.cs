namespace Umpire.Messages.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;

sealed class PipelineRun(
    Pipeline pipeline, MessageRoute route, IReadOnlyList<RouteHandler> handlers, HashSet<object> ran,
    IReadOnlyList<string> closeFailures) {
    internal const string NoHandlerCode = "message.no_handler";

    internal async Task ExecuteAsync(Envelope envelope) {
        CurrentEnvelope.Value = envelope;
        envelope.State = EnvelopeState.Running;
        var fault = new FirstFault(envelope);
        try {
            await UntilHandledAsync(envelope);
        } catch (Exception e) {
            fault.Add(e);
        }
        envelope.Stage = EnvelopeStage.AfterHooks;
        await EachAfterAsync(NotRan(route.AfterHooks), envelope, fault);
        envelope.Stage = EnvelopeStage.AfterSteps;
        await EachAfterAsync(route.AfterSteps, envelope, fault);
        envelope.Stage = EnvelopeStage.Done;
        fault.ThrowIfAny();
    }

    async Task UntilHandledAsync(Envelope envelope) {
        envelope.Stage = EnvelopeStage.BeforeSteps;
        if (!await BeforeAsync(Instances<IBeforeCall>(route.BeforeValidationSteps, envelope), envelope)) {
            return;
        }
        envelope.Stage = EnvelopeStage.Validate;
        foreach (var validator in Instances<IValidation>(route.Validators, envelope)) {
            if (validator.Validate(envelope) is { } error) {
                envelope.Reject(error);
                return;
            }
            if (envelope.EndedRun) {
                return;
            }
        }
        envelope.Stage = EnvelopeStage.BeforeSteps;
        if (!await BeforeAsync(Instances<IBeforeCall>(route.BeforeSteps, envelope), envelope)) {
            return;
        }
        envelope.Stage = EnvelopeStage.BeforeHooks;
        if (!await BeforeAsync(Instances<IBeforeCall>(NotRan(route.BeforeHooks), envelope), envelope)) {
            return;
        }
        envelope.Stage = EnvelopeStage.Handle;
        envelope.Accept(await HandleAsync(envelope));
    }

    Type[] NotRan(IReadOnlyList<Type> hooks) => [.. hooks.Where(hook => ran.Add(new RanHook(hook)))];

    static async Task<bool> BeforeAsync(IEnumerable<IBeforeCall> calls, Envelope envelope) {
        foreach (var call in calls) {
            var message = await call.CallAsync(envelope);
            if (envelope.State == EnvelopeState.Rejected || envelope.EndedRun) {
                return false;
            }
            envelope.Replace(message);
        }
        return true;
    }

    async Task<IMessageResult> HandleAsync(Envelope envelope) {
        if (pipeline.Single) {
            if (handlers.Count == 0) {
                return EnvelopeResults.Failed(envelope.Message.GetType(), new Error(NoHandlerCode, NoHandlerText(envelope)));
            }
            var handler = handlers[0];
            ran.Add(handler.Handler);
            return await pipeline.CallAsync(handler, Resolve(handler, envelope), envelope);
        }
        var result = EnvelopeResults.Done(envelope.Message.GetType());
        foreach (var handler in handlers.Where(h => ran.Add(h.Handler))) {
            var handled = await OneOfManyAsync(handler, envelope);
            if (!handled.IsSuccess && result.IsSuccess) {
                result = EnvelopeResults.Failed(envelope.Message.GetType(), handled.Error!);
            }
        }
        return result;
    }

    string NoHandlerText(Envelope envelope) {
        var message = envelope.Message.GetType();
        return closeFailures.Count > 0
            ? $"{message.FullName} has no handler in the pipeline of {pipeline.Message.Name}. "
                + string.Join(" ", closeFailures)
                + " Change the message, or change the constraints of the open handler."
            : $"{message.FullName} has no handler in the pipeline of {pipeline.Message.Name}. Add one handler for it: "
                + $"a class that implements IHandler<{message.Name}> or IHandler<{message.Name}, TResponse>, "
                + "directly or through a handler base.";
    }

    async Task<IMessageResult> OneOfManyAsync(RouteHandler handler, Envelope envelope) {
        try {
            return await pipeline.CallAsync(handler, Resolve(handler, envelope), envelope);
        } catch (Exception e)
            when (e is not OperationCanceledException || !envelope.Cancellation.IsCancellationRequested) {
            envelope.AddHandlerException(e);
            return EnvelopeResults.Failed(
                envelope.Message.GetType(), new Error(EnvelopeResults.FaultCode, $"{handler.Handler.Name} failed: {e.Message}"));
        }
    }

    static async Task EachAfterAsync(IReadOnlyList<Type> calls, Envelope envelope, FirstFault fault) {
        foreach (var call in calls) {
            try {
                await Resolve<IAfterCall>(call, envelope).CallAsync(envelope);
            } catch (Exception e) {
                fault.Add(e);
            }
        }
    }

    static object Resolve(RouteHandler handler, Envelope envelope) =>
        Resolve<IHandler>(handler.Handler, envelope);

    static List<T> Instances<T>(IReadOnlyList<Type> types, Envelope envelope) =>
        [.. types.Select(type => Resolve<T>(type, envelope))];

    static T Resolve<T>(Type type, Envelope envelope) =>
        (T)ActivatorUtilities.GetServiceOrCreateInstance(envelope.Services, type);
}
