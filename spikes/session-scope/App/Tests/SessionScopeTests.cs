namespace SessionNotes.Tests;

using Microsoft.Extensions.DependencyInjection;
using SessionNotes.Features.Notebook.Presenters;
using SessionNotes.Features.Notebook.Slices.CreateNote;
using SessionNotes.Host;
using SessionNotes.Plugins.Sessions.Infrastructure;
using Umpire.Kernels;
using Umpire.Vsa.Composition;
using Umpire.Vsa.Contracts.Requests;

public sealed class SessionScopeTests {
    SessionTestHost host = default!;
    AppInstance app = default!;

    SessionHub Hub => host.Root.GetRequiredService<SessionHub>();

    [SetUp]
    public void Start() {
        host = new SessionTestHost();
        app = new SessionNotesApp().Run(host);
    }

    [TearDown]
    public async Task Stop() {
        app.Stop();
        await app.DisposeAsync();
    }

    [Test]
    public async Task PathA_the_event_reaches_the_handlers_of_the_same_scope() {
        await using var one = host.Open();
        await one.Notebook.CreateAsync("a");
        Assert.Multiple(() => {
            Assert.That(one.Notebook.Notes.Select(n => n.Title), Is.EqualTo(new[] { "a" }));
            Assert.That(one.Notebook.Trace, Is.EqualTo(new[] { "event", "response" }));
            Assert.That(one.Tally.Seen, Is.EqualTo(new[] { nameof(NoteCreated) }));
        });
    }

    [Test]
    public async Task PathB_only_a_subscribed_session_gets_the_operation_out() {
        await using var one = host.Open();
        await using var two = host.Open();
        await using var three = host.Open();
        await two.Notebook.LoadAsync();
        _ = three.Notebook;
        await one.Notebook.CreateAsync("a");
        await Hub.IdleAsync();
        Assert.Multiple(() => {
            Assert.That(two.Notebook.Notes.Select(n => n.Title), Is.EqualTo(new[] { "a" }));
            Assert.That(two.Notebook.Trace, Is.EqualTo(new[] { "event" }));
            Assert.That(two.Tally.Count, Is.EqualTo(1));
            Assert.That(three.Notebook.Notes, Is.Empty);
            Assert.That(three.Tally.Count, Is.EqualTo(0));
            Assert.That(one.Tally.Count, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task PathB_keeps_the_order_of_the_events_for_each_session() {
        await using var one = host.Open();
        await using var slow = host.Open(maxDelayMs: 5);
        await slow.Notebook.LoadAsync();
        var titles = Enumerable.Range(0, 40).Select(i => $"n{i}").ToArray();
        foreach (var title in titles) {
            await one.Notebook.CreateAsync(title);
        }
        await Hub.IdleAsync();
        Assert.Multiple(() => {
            Assert.That(slow.Notebook.Notes.Select(n => n.Title), Is.EqualTo(titles));
            Assert.That(slow.Overlaps, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task A_unit_scope_forwards_its_events_to_its_session() {
        await using var one = host.Open();
        await using var two = host.Open();
        await two.Notebook.LoadAsync();
        NotebookPresenter? unitPresenter = null;
        await one.Session.InUnitAsync(async unit => {
            unitPresenter = unit.GetRequiredService<NotebookPresenter>();
            return await unit.GetRequiredService<IRequestSender>().SendAsync(new CreateNoteRequest("u"));
        });
        await Hub.IdleAsync();
        Assert.Multiple(() => {
            Assert.That(unitPresenter, Is.Not.SameAs(one.Notebook));
            Assert.That(one.Notebook.Notes.Select(n => n.Title), Is.EqualTo(new[] { "u" }));
            Assert.That(one.Tally.Count, Is.EqualTo(1));
            Assert.That(two.Notebook.Notes.Select(n => n.Title), Is.EqualTo(new[] { "u" }));
            Assert.That(one.Session.IsClosed, Is.False);
        });
    }

    [Test]
    public async Task The_end_of_the_scope_ends_the_subscription() {
        await using var one = host.Open();
        var two = host.Open();
        await two.Notebook.LoadAsync();
        Assert.That(Hub.Subscribers, Is.EqualTo(1));
        await two.DisposeAsync();
        Assert.That(Hub.Subscribers, Is.EqualTo(0));
        await one.Notebook.CreateAsync("a");
        await Hub.IdleAsync();
        Assert.That(two.Session.IsClosed, Is.True);
    }

    [Test]
    public async Task A_send_of_the_local_host_is_a_new_session_with_no_subscription() {
        await using var one = host.Open();
        await one.Notebook.LoadAsync();
        var created = await host.SendAsync(new CreateNoteRequest("from the host"));
        await Hub.IdleAsync();
        Assert.Multiple(() => {
            Assert.That(created.IsSuccess, Is.True);
            Assert.That(one.Notebook.Notes.Select(n => n.Title), Is.EqualTo(new[] { "from the host" }));
            Assert.That(Hub.Subscribers, Is.EqualTo(1));
        });
    }
}
