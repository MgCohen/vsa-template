namespace SessionNotes.Plugins.Sessions;

using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.DependencyInjection;
using SessionNotes.Plugins.Sessions.Handlers.Events;
using SessionNotes.Plugins.Sessions.Infrastructure;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Composition;
using Umpire.Vsa.Contracts.Events;
using Umpire.Vsa.Handlers.Events;

public sealed class SessionsPlugin : Plugin {
    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<SessionHub>();
        services.AddScoped<SessionSlot>();
        services.AddScoped(s => s.GetRequiredService<SessionSlot>().Resolve(s));
        services.AddScoped<SessionTally>();
        services.AddScoped<CircuitHandler, SessionCircuitHandler>();
        services.AddPipeline(SessionPipeline.Builder().Handlers(typeof(OperationOut<>)));
    }
}

public static class SessionPipeline {
    public static PipelineBuilder<IntegrationEvent> Builder() =>
        new PipelineBuilder<IntegrationEvent>()
            .HandlersOf(typeof(ISessionHandler))
            .CallsEventHandlers();
}
