namespace Umpire.Vsa.Plugins.JsInterop.Commands;

public sealed record ReadLocal(string Key) : JsCommand<string?> {
    public override string Function => "localStorage.getItem";

    public override object?[] Arguments => [Key];
}
