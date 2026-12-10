namespace Composition.Tests;

using Composition.Tests.Gadgets;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Infrastructure;

public sealed class DefaultRepositoryTests {
    [Test]
    public void A_closed_repository_of_a_module_wins_over_the_default() {
        using var provider = new TestApp(new GadgetModule()).Compose(new ServiceCollection()).BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.That(scope.ServiceProvider.GetRequiredService<IRepository<Gadget, int>>(), Is.TypeOf<GadgetRepository>());
    }

    [Test]
    public async Task With_no_registration_the_default_repository_keeps_the_entities_between_scopes() {
        using var provider = new TestApp().Compose(new ServiceCollection()).BuildServiceProvider();

        using (var first = provider.CreateScope()) {
            var repository = first.ServiceProvider.GetRequiredService<IRepository<Gadget, int>>();
            Assert.That(repository, Is.TypeOf<InMemoryRepository<Gadget, int>>());
            repository.Add(new Gadget(7));
            await repository.SaveChangesAsync(CancellationToken.None);
        }
        using var second = provider.CreateScope();

        var found = await second.ServiceProvider.GetRequiredService<IRepository<Gadget, int>>().GetAsync(7, CancellationToken.None);

        Assert.That(found?.Id, Is.EqualTo(7));
    }

    [Test]
    public void The_open_descriptor_close_does_not_change_the_default_repository() {
        var services = new TestApp(new GadgetCounterModule()).Compose(new ServiceCollection());

        var repositories = services.Where(service => service.ServiceType.IsGenericType
            && service.ServiceType.GetGenericTypeDefinition() == typeof(IRepository<,>)).ToList();

        Assert.That(repositories, Has.Count.EqualTo(1));
        Assert.That(repositories[0].ServiceType, Is.EqualTo(typeof(IRepository<,>)));
        Assert.That(repositories[0].ImplementationType, Is.EqualTo(typeof(InMemoryRepository<,>)));
    }

    [Test]
    public async Task A_json_repository_reads_an_entity_with_a_public_constructor_after_a_save() {
        var folder = NewFolder();
        try {
            using var provider = JsonProvider(folder);
            await Save(provider, new Gadget(7));
            using var scope = provider.CreateScope();

            var found = await scope.ServiceProvider.GetRequiredService<IRepository<Gadget, int>>().GetAsync(7, CancellationToken.None);

            Assert.That(File.Exists(Path.Combine(folder, "Gadgets", "gadget-7.json")), Is.True);
            Assert.That(found?.Id, Is.EqualTo(7));
        } finally {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public async Task A_json_repository_reads_an_entity_with_a_private_constructor_and_private_setters_after_a_save() {
        var folder = NewFolder();
        try {
            using var provider = JsonProvider(folder);
            await Save(provider, Widget.Create(7, "seven"));
            using var scope = provider.CreateScope();

            var found = await scope.ServiceProvider.GetRequiredService<IRepository<Widget, int>>().GetAsync(7, CancellationToken.None);

            Assert.That(found?.Id, Is.EqualTo(7));
            Assert.That(found?.Label, Is.EqualTo("seven"));
        } finally {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public async Task A_json_repository_reads_an_entity_whose_id_is_the_default_value() {
        var folder = NewFolder();
        try {
            using var provider = JsonProvider(folder);
            await Save(provider, Widget.Create(0, "zero"));
            using var scope = provider.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<Widget, int>>();

            var found = await repository.GetAsync(0, CancellationToken.None);
            var listed = await repository.ListAsync(_ => true, CancellationToken.None);

            Assert.That(found?.Label, Is.EqualTo("zero"));
            Assert.That(listed.Select(widget => widget.Id), Is.EqualTo(new[] { 0 }));
        } finally {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public void A_json_repository_stops_on_a_file_that_it_cannot_read_into_the_entity() {
        var folder = NewFolder();
        try {
            using var provider = JsonProvider(folder);
            Directory.CreateDirectory(Path.Combine(folder, "Widgets"));
            File.WriteAllText(Path.Combine(folder, "Widgets", "widget-7.json"), "{ \"id\": 7, \"label\": ");
            using var scope = provider.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<Widget, int>>();

            Assert.That(() => repository.GetAsync(7, CancellationToken.None),
                Throws.TypeOf<InvalidDataException>().With.Message.Contains("widget-7.json").And.Message.Contains("Widget"));
        } finally {
            Directory.Delete(folder, true);
        }
    }

    [Test]
    public void A_json_repository_stops_on_a_file_with_no_id() {
        var folder = NewFolder();
        try {
            using var provider = JsonProvider(folder);
            Directory.CreateDirectory(Path.Combine(folder, "Widgets"));
            File.WriteAllText(Path.Combine(folder, "Widgets", "widget-7.json"), "{ \"label\": \"seven\" }");
            using var scope = provider.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<Widget, int>>();

            Assert.That(() => repository.GetAsync(7, CancellationToken.None), Throws.TypeOf<InvalidDataException>());
        } finally {
            Directory.Delete(folder, true);
        }
    }

    static string NewFolder() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "umpire", Guid.NewGuid().ToString("N"))).FullName;

    static async Task Save<T>(ServiceProvider provider, T entity) where T : Umpire.Vsa.Domain.Entity<int> {
        using var scope = provider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRepository<T, int>>();
        repository.Add(entity);
        await repository.SaveChangesAsync(CancellationToken.None);
    }

    static ServiceProvider JsonProvider(string folder) {
        var services = new TestApp().Compose(new ServiceCollection());
        services.AddJsonRepository<Gadget, int>(Path.Combine(folder, "Gadgets"), id => $"gadget-{id}");
        services.AddJsonRepository<Widget, int>(Path.Combine(folder, "Widgets"), id => $"widget-{id}");
        return services.BuildServiceProvider();
    }

    [Test]
    public void AddJsonRepository_replaces_the_default_for_one_entity() {
        var services = new TestApp().Compose(new ServiceCollection());
        services.AddJsonRepository<Gadget, int>(Path.GetTempPath(), id => id.ToString());
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.That(scope.ServiceProvider.GetRequiredService<IRepository<Gadget, int>>(), Is.TypeOf<JsonFileRepository<Gadget, int>>());
    }
}
