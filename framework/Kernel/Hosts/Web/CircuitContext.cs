namespace Umpire.Hosts.Web;

using Microsoft.AspNetCore.Components.Server.Circuits;
using Umpire.Messages.Handlers;

sealed class CircuitContext(ScopeContext scope, IServiceProvider services) : CircuitHandler {
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken) {
        scope.Context ??= SynchronizationContext.Current;
        services.JoinRouter();
        return Task.CompletedTask;
    }
}
