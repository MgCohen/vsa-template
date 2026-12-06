namespace ViewSpike.Tests;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Umpire.Vsa.Testing.Unit;
using ViewSpike.Features.Notebook.Presenters;

public sealed class NotebookPresenterTests : VsaUnitTest {
    static readonly string[] firstOnly = ["First"];
    static readonly string[] clipboardCall = ["navigator.clipboard.writeText: First\n\nText"];

    [Test]
    public async Task The_first_view_loads_the_notes() {
        Events.RunHandlers = true;
        using var scope = Provider.CreateScope();
        var notebook = scope.ServiceProvider.GetRequiredService<NotebookPresenter>();
        notebook.Draft.Title = "First";
        await notebook.CreateAsync();
        using var other = Provider.CreateScope();
        var shown = other.ServiceProvider.GetRequiredService<NotebookPresenter>();

        await shown.ShowAsync();

        Assert.That(shown.Notes.Select(n => n.Title), Is.EqualTo(firstOnly));
        Assert.That(shown.ShowEmpty, Is.False);
    }

    [Test]
    public async Task A_second_view_does_not_load_again() {
        using var scope = Provider.CreateScope();
        var notebook = scope.ServiceProvider.GetRequiredService<NotebookPresenter>();
        var changed = 0;
        notebook.Changed += () => changed++;

        await notebook.ShowAsync();
        var afterFirst = changed;
        await notebook.ShowAsync();

        Assert.That(changed, Is.EqualTo(afterFirst));
    }

    [Test]
    public async Task A_created_note_clears_the_draft() {
        Events.RunHandlers = true;
        using var scope = Provider.CreateScope();
        var notebook = scope.ServiceProvider.GetRequiredService<NotebookPresenter>();
        notebook.Draft.Title = "First";
        notebook.Draft.Pinned = true;

        await notebook.CreateAsync();

        Assert.That(notebook.Draft.Title, Is.Empty);
        Assert.That(notebook.Notes.Single().PinnedText, Is.EqualTo("true"));
        Assert.That(notebook.Create.Failed, Is.False);
    }

    [Test]
    public async Task An_empty_title_gives_the_title_error_and_keeps_the_draft() {
        using var scope = Provider.CreateScope();
        var notebook = scope.ServiceProvider.GetRequiredService<NotebookPresenter>();
        notebook.Draft.Body = "Text";

        await notebook.CreateAsync();

        Assert.That(notebook.TitleError, Is.Not.Null);
        Assert.That(notebook.Draft.Body, Is.EqualTo("Text"));
        Assert.That(notebook.Create.Busy, Is.False);
    }

    [Test]
    public async Task A_failed_delete_marks_only_its_own_row() {
        Events.RunHandlers = true;
        using var scope = Provider.CreateScope();
        var notebook = scope.ServiceProvider.GetRequiredService<NotebookPresenter>();
        notebook.Draft.Title = "First";
        await notebook.CreateAsync();
        notebook.Draft.Title = "Second";
        await notebook.CreateAsync();
        var first = notebook.Notes[0];
        await first.Delete.RunAsync();

        await first.Delete.RunAsync();

        Assert.That(first.Delete.Op.Failed, Is.True);
        Assert.That(notebook.Notes.Single().Delete.Op.Failed, Is.False);
    }

    [Test]
    public async Task Copy_sends_the_title_and_the_body_to_the_clipboard() {
        Events.RunHandlers = true;
        using var scope = Provider.CreateScope();
        var notebook = scope.ServiceProvider.GetRequiredService<NotebookPresenter>();
        var js = (RecordingJsRuntime)scope.ServiceProvider.GetRequiredService<IJSRuntime>();
        notebook.Draft.Title = "First";
        notebook.Draft.Body = "Text";
        await notebook.CreateAsync();

        await notebook.Notes[0].Copy.RunAsync();

        Assert.That(notebook.Notes[0].Copy.Op.Failed, Is.False, notebook.Notes[0].Copy.Op.Error);
        Assert.That(js.Calls, Is.EqualTo(clipboardCall));
    }

    protected override void Configure(IServiceCollection services) =>
        services.AddScoped<IJSRuntime, RecordingJsRuntime>();
}
