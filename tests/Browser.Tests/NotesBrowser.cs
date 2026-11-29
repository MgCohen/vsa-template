using Microsoft.Playwright;

namespace Browser.Tests;

public sealed class NotesBrowser : IAsyncDisposable {
    const string CircuitRendered = "() => document.body.innerHTML.includes('<!--!-->')";

    readonly IPlaywright playwright;
    readonly IBrowser browser;
    readonly List<IBrowserContext> contexts = [];

    NotesBrowser(IPlaywright playwright, IBrowser browser, NotesServer server) {
        this.playwright = playwright;
        this.browser = browser;
        Server = server;
    }

    public NotesServer Server { get; }

    public static async Task<NotesBrowser> StartAsync(NotesServer server) {
        var playwright = await Playwright.CreateAsync();
        try {
            var browser = await playwright.Chromium.LaunchAsync();
            return new NotesBrowser(playwright, browser, server);
        } catch {
            playwright.Dispose();
            throw;
        }
    }

    public async Task<NotesPage> OpenPageAsync() {
        var context = await browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = Server.Url.ToString() });
        contexts.Add(context);
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await page.WaitForFunctionAsync(CircuitRendered);
        return new NotesPage(page);
    }

    public async ValueTask DisposeAsync() {
        foreach (var context in contexts) {
            await context.CloseAsync();
        }
        await browser.CloseAsync();
        playwright.Dispose();
    }
}
