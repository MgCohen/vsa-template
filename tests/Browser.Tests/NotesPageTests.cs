using Microsoft.Playwright;
using Tests.Shared;

namespace Browser.Tests;

[Category("Browser")]
[NonParallelizable]
public sealed class NotesPageTests {
    IDisposable? notesLock;
    NotesServer? server;
    NotesBrowser? browser;

    NotesBrowser Browser => browser ?? throw new InvalidOperationException("The browser did not start.");

    [OneTimeSetUp]
    public async Task Start() {
        notesLock = FixtureLock.Take("Notes");
        server = await NotesServer.StartAsync();
        browser = await NotesBrowser.StartAsync(server);
    }

    [OneTimeTearDown]
    public async Task Stop() {
        if (browser is not null) {
            await browser.DisposeAsync();
        }
        if (server is not null) {
            await server.DisposeAsync();
        }
        notesLock?.Dispose();
    }

    [Test]
    public async Task A_note_created_in_the_page_shows_in_the_list() {
        var notes = await Browser.OpenPageAsync();
        var title = $"Note {Guid.NewGuid():N}";

        await notes.CreateNoteAsync(title);

        await Assertions.Expect(notes.Note(title)).ToBeVisibleAsync();
        await Assertions.Expect(notes.TitleInput).ToHaveValueAsync("");
    }
}
