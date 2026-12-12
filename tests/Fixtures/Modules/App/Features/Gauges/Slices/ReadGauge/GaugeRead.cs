namespace Gauges.Slices.ReadGauge;

using Umpire.Vsa.Events;

public sealed record GaugeRead(int Value) : IntegrationEvent;
