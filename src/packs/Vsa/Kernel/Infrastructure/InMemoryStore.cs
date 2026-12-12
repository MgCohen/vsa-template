namespace Umpire.Vsa.Infrastructure;

using System.Collections.Concurrent;
using Umpire.Vsa.Domain;

public sealed class InMemoryStore<T, TId> where T : Entity<TId> where TId : notnull {
    public ConcurrentDictionary<TId, T> Entities { get; } = new();
}
