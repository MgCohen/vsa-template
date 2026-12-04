namespace SlotSpike;

public interface ISlot<in TComponent>;

public enum Count { One, Many }

public abstract record Slot(int Order, Count Count);

public abstract record Slot<TComponent>(int Order, Count Count = Count.Many) : Slot(Order, Count), ISlot<TComponent>;

public abstract class SlotBuilder<TSelf, TResult>
    where TSelf : SlotBuilder<TSelf, TResult>
    where TResult : new() {
    readonly Dictionary<Type, Entry> entries = [];
    bool defined;

    protected abstract void Define();

    public TSelf WithSlot<TSlot, TComponent>(Action<TResult, TComponent> apply, params TComponent[] defaults)
        where TSlot : Slot, ISlot<TComponent>, new() {
        EnsureDefined();
        entries[typeof(TSlot)] = new Entry(new TSlot(), (result, c) => apply(result, (TComponent)c), [.. defaults.Cast<object>()]);
        return (TSelf)this;
    }

    public TSelf Add<TSlot, TComponent>(TComponent component) where TSlot : ISlot<TComponent> {
        EnsureDefined();
        var entry = entries[typeof(TSlot)];
        if (entry.Slot.Count == Count.One) {
            entry.Added.Clear();
        }
        entry.Added.Add(component!);
        return (TSelf)this;
    }

    public TResult Build() {
        EnsureDefined();
        var result = new TResult();
        foreach (var entry in entries.Values.OrderBy(e => e.Slot.Order)) {
            foreach (var component in entry.Added.Count > 0 ? entry.Added : entry.Defaults) {
                entry.Apply(result, component);
            }
        }
        return result;
    }

    void EnsureDefined() {
        if (!defined) {
            defined = true;
            Define();
        }
    }

    sealed record Entry(Slot Slot, Action<TResult, object> Apply, List<object> Defaults) {
        public List<object> Added { get; } = [];
    }
}
