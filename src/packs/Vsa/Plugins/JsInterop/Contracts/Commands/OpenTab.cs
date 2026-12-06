namespace Umpire.Vsa.Plugins.JsInterop.Contracts.Commands;

using Umpire.Messages.Contracts;

public sealed record OpenTab(string Url) : JsCommand<Unit> {
    public const string NewTab = "_blank";
    public const string NoOpener = "noopener";

    public override string Function => "open";

    public override object?[] Arguments => [Url, NewTab, NoOpener];
}
