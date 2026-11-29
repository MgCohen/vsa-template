namespace Notes.Tests;

using Microsoft.Extensions.DependencyInjection;
using Notes.Features.Notebook.Presenters;
using Umpire.Vsa.Testing.Unit;

public sealed class NotebookPresenterTests : VsaUnitTest {
    [Test]
    public async Task The_presenter_shows_the_note_from_the_event_of_its_own_request() {
        Events.RunHandlers = true;
        using var scope = Provider.CreateScope();
        var notebook = scope.ServiceProvider.GetRequiredService<NotebookPresenter>();
        var changed = 0;
        notebook.Changed += () => changed++;

        await notebook.CreateAsync("First");

        Assert.That(notebook.Notes.Single().Title, Is.EqualTo("First"));
        Assert.That(notebook.Create.Error, Is.Null);
        Assert.That(changed, Is.GreaterThanOrEqualTo(3));
    }

    [Test]
    public async Task The_presenter_of_another_scope_does_not_get_the_event() {
        Events.RunHandlers = true;
        using var mine = Provider.CreateScope();
        using var other = Provider.CreateScope();
        var watcher = other.ServiceProvider.GetRequiredService<NotebookPresenter>();

        await mine.ServiceProvider.GetRequiredService<NotebookPresenter>().CreateAsync("First");

        Assert.That(watcher.Notes, Is.Empty);
    }

    [Test]
    public async Task By_default_a_unit_test_records_the_event_and_runs_no_handler() {
        using var scope = Provider.CreateScope();
        var notebook = scope.ServiceProvider.GetRequiredService<NotebookPresenter>();

        await notebook.CreateAsync("First");

        Assert.That(Events.Published, Has.Count.EqualTo(1));
        Assert.That(notebook.Notes, Is.Empty);
    }
}
