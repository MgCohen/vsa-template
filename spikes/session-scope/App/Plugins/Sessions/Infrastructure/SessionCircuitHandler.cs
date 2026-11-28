namespace SessionNotes.Plugins.Sessions.Infrastructure;

using Microsoft.AspNetCore.Components.Server.Circuits;

public sealed class SessionCircuitHandler(Session session) : CircuitHandler {
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken) {
        session.Kind = "circuit";
        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken) {
        session.Close();
        return Task.CompletedTask;
    }
}
