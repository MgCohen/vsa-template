namespace Umpire.Vsa.Plugins.JsInterop.Handlers.Commands;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Handlers.Commands;
using Umpire.Vsa.Plugins.JsInterop.Contracts.Commands;

public sealed class JsCommandHandler<TResult>(IServiceProvider services) : CommandHandler<JsCommand<TResult>, TResult> {
    public const string NoRuntimeCode = "js.no_runtime";
    public const string FailedCode = "js.failed";

    public override async Task<Result<TResult>> HandleAsync(IEnvelope<JsCommand<TResult>> envelope) {
        var command = envelope.Message;
        if (services.GetService<IJSRuntime>() is not { } js) {
            return new Error(NoRuntimeCode,
                $"{command.GetType().Name} calls the JS function {command.Function}, and this host has no JS runtime. "
                + "Send JS commands only from a web app with views.");
        }
        try {
            if (typeof(TResult) == typeof(Unit)) {
                await js.InvokeVoidAsync(command.Function, envelope.Cancellation, command.Arguments);
                return (TResult)(object)Unit.Value;
            }
            return await js.InvokeAsync<TResult>(command.Function, envelope.Cancellation, command.Arguments);
        } catch (Exception e) when (IsJsFailure(e, envelope.Cancellation)) {
            return new Error(FailedCode,
                $"{command.GetType().Name} failed in the JS function {command.Function}: {e.Message}");
        }
    }

    static bool IsJsFailure(Exception e, CancellationToken cancellation) =>
        e is JSException or JSDisconnectedException or InvalidOperationException
        || (e is OperationCanceledException && !cancellation.IsCancellationRequested);
}
