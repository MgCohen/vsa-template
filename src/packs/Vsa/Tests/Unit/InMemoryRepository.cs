namespace Umpire.Vsa.Testing.Unit;

using Umpire.Vsa.Domain;
using Umpire.Vsa.Infrastructure;

public sealed class InMemoryRepository<T, TId>() : Umpire.Vsa.Infrastructure.InMemoryRepository<T, TId>(new InMemoryStore<T, TId>())
    where T : Entity<TId>
    where TId : notnull {
    public int SaveCount { get; private set; }

    public InMemoryRepository<T, TId> With(params T[] entities) {
        foreach (var entity in entities) {
            Store(entity);
        }
        return this;
    }

    public override async Task SaveChangesAsync(CancellationToken ct) {
        await base.SaveChangesAsync(ct);
        SaveCount++;
    }
}
