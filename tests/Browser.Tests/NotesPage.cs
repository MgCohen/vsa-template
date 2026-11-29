using Microsoft.Playwright;

namespace Browser.Tests;

public sealed class NotesPage(IPage page) {
    public IPage Page { get; } = page;

    public ILocator TitleInput => Page.GetByLabel("Title");

    public ILocator AddButton => Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Add" });

    public ILocator Notes => Page.GetByRole(AriaRole.Listitem);

    public ILocator Note(string title) => Notes.Filter(new LocatorFilterOptions { HasText = title });

    public async Task CreateNoteAsync(string title) {
        await TitleInput.FillAsync(title);
        await AddButton.ClickAsync();
    }
}
