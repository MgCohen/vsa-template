namespace ViewKit.Views;

using Microsoft.AspNetCore.Components;

public abstract class PageLayout : View {
    [Parameter] public RenderFragment? Body { get; set; }
}
