namespace Gauges.Presenters;

using Gauges.Domain.Shared;
using Gauges.Slices.ReadGauge;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Events;
using Umpire.Vsa.Presenters;

public sealed class GaugePresenter<T>(IBus bus)
    : Presenter(bus), IIntegrationEventHandler<GaugeRead>
    where T : struct, IGauge {
    public int Last { get; private set; }

    public Task<Result> HandleAsync(IEnvelope<GaugeRead> envelope) {
        Last = envelope.Message.Value;
        return Task.FromResult(Result.Success);
    }
}
