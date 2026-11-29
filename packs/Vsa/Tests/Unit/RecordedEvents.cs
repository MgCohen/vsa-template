namespace Umpire.Vsa.Testing.Unit;

using Umpire.Vsa.Contracts.Events;

public sealed class RecordedEvents {
    readonly List<IntegrationEvent> published = [];

    public IReadOnlyList<IntegrationEvent> Published {
        get {
            lock (published) {
                return [.. published];
            }
        }
    }

    public bool RunHandlers { get; set; }

    public IEnumerable<TEvent> OfType<TEvent>() where TEvent : IntegrationEvent => Published.OfType<TEvent>();

    internal void Add(IntegrationEvent published) {
        lock (this.published) {
            if (!this.published.Exists(recorded => ReferenceEquals(recorded, published))) {
                this.published.Add(published);
            }
        }
    }
}
