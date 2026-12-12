namespace Composition.Tests.Gadgets;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Vsa.Domain;
using Umpire.Vsa.Infrastructure;

public sealed class Gadget : Entity<int> {
    public Gadget(int id) => Id = id;
}

public sealed class GadgetRepository() : InMemoryRepository<Gadget, int>(new InMemoryStore<Gadget, int>());

public sealed class GadgetCounter(IRepository<Gadget, int> repository) {
    public IRepository<Gadget, int> Repository { get; } = repository;
}

public sealed class GadgetModule : Module {
    protected override void Configure(IServiceCollection services) =>
        services.AddScoped<IRepository<Gadget, int>, GadgetRepository>();
}

public sealed class GadgetCounterModule : Module {
    protected override void Configure(IServiceCollection services) => services.AddScoped<GadgetCounter>();
}

public sealed class Widget : Entity<int> {
    Widget() { }

    public string Label { get; private set; } = "";

    public static Widget Create(int id, string label) => new() { Id = id, Label = label };
}

public sealed class Sprocket : Entity<int> {
    Sprocket() { }

    Sprocket(int id, string name) {
        Id = id;
        Name = name;
    }

    public string Name { get; } = "";

    public int NameLength => Name.Length;

    public static Sprocket Create(int id, string name) => new(id, name);
}

public sealed class Ledger : Entity<int> {
    readonly List<string> lines = [];

    Ledger() { }

    public IReadOnlyList<string> Lines => lines;

    public static Ledger Create(int id, string line) {
        var ledger = new Ledger { Id = id };
        ledger.lines.Add(line);
        return ledger;
    }
}

public sealed class Bolt : Entity<int> {
    Bolt(int id) => Id = id;

    public static Bolt Create(int id) => new(id);
}

public readonly record struct GearId(Guid Value);

public sealed class Gear : Entity<GearId> {
    Gear() { }

    public string Label { get; private set; } = "";

    public static Gear Create(GearId id, string label) => new() { Id = id, Label = label };
}

public sealed class Fuse : Entity<int> {
    Fuse() { }

    public string Rating {
        get;
        private set => field = value.Length > 0 ? value : throw new ArgumentException("A fuse has a rating.", nameof(value));
    } = "";

    public static Fuse Create(int id, string rating) => new() { Id = id, Rating = rating };
}
