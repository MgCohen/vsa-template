namespace Signals.Slices.Ring;

using Umpire.Vsa.Events;

public sealed record Rang(string Bell) : IntegrationEvent;
