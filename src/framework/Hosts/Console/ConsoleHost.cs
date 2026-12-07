namespace Umpire.Hosts.Console;

using Microsoft.Extensions.DependencyInjection;
using System.Runtime.InteropServices;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Serialization;

public class ConsoleHost : AppHost {
    readonly CancellationTokenSource stopping = new();
    readonly CancellationTokenSource signalled = new();
    Result<object> request;
    AppSignals? signals;
    PosixSignalRegistration? terminate;
    Task? work;

    public ConsoleHost() {
    }

    public ConsoleHost(string[] args) : base(args) {
    }

    public override void Dispose() {
        signals?.Dispose();
        signals = null;
        terminate?.Dispose();
        terminate = null;
        stopping.Cancel();
        try {
            work?.GetAwaiter().GetResult();
        } catch (OperationCanceledException) {
        }
        stopping.Dispose();
        signalled.Dispose();
        base.Dispose();
    }

    protected override IServiceProvider BuildProvider(IServiceCollection services) {
        var provider = base.BuildProvider(services);
        request = RequestOf(provider);
        return provider;
    }

    protected override void Start(IServiceProvider services, AppStop stop) {
        var selected = request;
        Action onSignal = CancelsOnSignal(selected.Value) ? CancelOperation : () => stop.Request();
        signals = AppSignals.Listen(onSignal);
        terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context => {
            context.Cancel = true;
            onSignal();
        });
        work = HostWork.Run(() => Run(services, selected, stop));
    }

    protected virtual Result<object> RequestOf(IServiceProvider provider) {
        var key = CommandLine.KeyOf(Args);
        var serializer = provider.GetRequiredService<ISerializer>();
        var type = serializer.Find<IRequest>(key);
        if (type.Error is { } error) {
            throw new InvalidOperationException($"Name one request on the command line: {error.Message}");
        }
        if (!Exposes(type.Value) || !MessageScan.IsHandled(provider.GetRequiredService<AppTypes>(), type.Value)) {
            throw new InvalidOperationException($"Name one request on the command line: the host does not run {key}.");
        }
        var values = CommandLine.ValuesOf(provider.GetRequiredService<HostArguments>());
        var read = serializer.FromJson<IRequest>(new Serialized(key, values));
        if (read.Error is { } notValid) {
            return notValid;
        }
        return (object)read.Value;
    }

    protected virtual bool Exposes(Type request) => true;

    protected virtual bool CancelsOnSignal(object request) => false;

    protected virtual int ExitCodeOf(IMessageResult result) =>
        result.Error is not null ? 1 : result.Value is IExitCode code ? code.ExitCode : 0;

    protected override HostArguments Arguments(string[] args) =>
        base.Arguments(CommandLine.Options(args));

    void CancelOperation() {
        try {
            signalled.Cancel();
        } catch (ObjectDisposedException) {
        }
    }

    async Task Run(IServiceProvider services, Result<object> selected, AppStop stop) {
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(stopping.Token, signalled.Token);
        try {
            using var scope = services.CreateScope();
            var result = selected.Error is { } notValid
                ? (Result<Unit>)notValid
                : await scope.ServiceProvider.GetRequiredService<Bus>()
                    .PublishObject(selected.Value, cancel.Token)
                    .ConfigureAwait(false);
            if (result.Error is { } error) {
                await System.Console.Error.WriteLineAsync($"{error.Code}: {error.Message}").ConfigureAwait(false);
            }
            stop.Request(ExitCodeOf(result));
        } catch (OperationCanceledException) when (signalled.IsCancellationRequested && !stopping.IsCancellationRequested) {
            stop.Request();
        } catch (Exception e) when (e is not OperationCanceledException || !cancel.IsCancellationRequested) {
            var name = selected.Value?.GetType().Name;
            await System.Console.Error.WriteLineAsync($"{name} failed: {e.Message}").ConfigureAwait(false);
            stop.Request(1);
        }
    }
}
