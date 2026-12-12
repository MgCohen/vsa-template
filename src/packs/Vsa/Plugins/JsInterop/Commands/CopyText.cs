namespace Umpire.Vsa.Plugins.JsInterop.Commands;

using Umpire.Messages.Contracts;

public sealed record CopyText(string Text) : JsCommand<Unit> {
    public override string Function => "navigator.clipboard.writeText";

    public override object?[] Arguments => [Text];
}
