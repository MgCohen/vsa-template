namespace Umpire.Vsa.Plugins.JsInterop.Contracts.Commands;

public sealed record AskConfirm(string Text) : JsCommand<bool> {
    public override string Function => "confirm";

    public override object?[] Arguments => [Text];
}
