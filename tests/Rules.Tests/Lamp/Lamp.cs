namespace Rules.Tests.Lamp;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Events;
using Umpire.Vsa.Presenters;

public sealed record Lit(string Color) : IntegrationEvent;

public sealed record Dimmed(string Color) : IntegrationEvent;

public sealed record Dark : IntegrationEvent;

public sealed class LampLog {
    readonly List<string> lines = [];

    public IReadOnlyList<string> Lines {
        get {
            lock (lines) {
                return [.. lines];
            }
        }
    }

    public void Add(string line) {
        lock (lines) {
            lines.Add(line);
        }
    }
}

public sealed class LampModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddSingleton<LampLog>();
}

public sealed class LampPresenter(IBus bus, LampLog log)
    : Presenter(bus), IIntegrationEventHandler<Lit>, IIntegrationEventHandler<Dimmed> {
    public Task<Result> HandleAsync(IEnvelope<Lit> envelope) {
        log.Add($"presenter:{envelope.Message.Color}");
        return Show();
    }

    public Task<Result> HandleAsync(IEnvelope<Dimmed> envelope) {
        log.Add($"presenter:{envelope.Message.Color}");
        return Show();
    }
}

public sealed class DimmedHandler(LampLog log) : IntegrationEventHandler<Dimmed> {
    public override Task<Result> HandleAsync(IEnvelope<Dimmed> envelope) {
        log.Add($"handler:{envelope.Message.Color}");
        return Done;
    }
}

public sealed class LitValidator(LampLog log) : Validator<Lit> {
    public const string Off = "lamp.off";

    public override Error? Validate(IEnvelope<Lit> envelope) {
        log.Add($"validate:{envelope.Message.Color}");
        return envelope.Message.Color == "off" ? new Error(Off, "The lamp is off.") : null;
    }
}

public sealed class LitUpperHook(LampLog log) : BeforeHook<Lit> {
    public override Task<Lit> BeforeAsync(IEnvelope<Lit> envelope) {
        log.Add($"upper:{envelope.Message.Color}");
        return Task.FromResult(envelope.Message with { Color = envelope.Message.Color.ToUpperInvariant() });
    }
}

public sealed class DimmedAfterHook(LampLog log) : AfterHook<Dimmed> {
    public override Task AfterAsync(IEnvelope<Dimmed> envelope, IMessageResult outcome) {
        log.Add($"after:{envelope.Message.Color}");
        return Task.CompletedTask;
    }
}
