namespace Umpire.Vsa.Infrastructure;

using Umpire.Vsa.Domain;

public class InMemoryRepository<T, TId>(InMemoryStore<T, TId> store) : IRepository<T, TId>
    where T : Entity<TId>
    where TId : notnull {
    readonly List<PendingChange> pending = [];

    public IReadOnlyCollection<T> Saved => [.. store.Entities.Values];

    public Task<T?> GetAsync(TId id, CancellationToken ct) =>
        Task.FromResult(store.Entities.TryGetValue(id, out var entity) ? entity : null);

    public Task<List<T>> ListAsync(Func<T, bool> where, CancellationToken ct) =>
        Task.FromResult(store.Entities.Values.Where(where).ToList());

    public void Add(T entity) => pending.Add(new PendingChange(entity, true));

    public void Remove(T entity) => pending.Add(new PendingChange(entity, false));

    public virtual Task SaveChangesAsync(CancellationToken ct) {
        foreach (var change in pending) {
            if (change.IsAdd) {
                store.Entities[change.Entity.Id] = change.Entity;
            } else {
                store.Entities.TryRemove(change.Entity.Id, out _);
            }
        }
        pending.Clear();
        return Task.CompletedTask;
    }

    protected void Store(T entity) => store.Entities[entity.Id] = entity;

    readonly record struct PendingChange(T Entity, bool IsAdd);
}
