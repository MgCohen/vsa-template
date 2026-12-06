namespace Umpire.Vsa.Plugins.JsInterop.Contracts.Commands;

using Umpire.Messages.Contracts;

public sealed record WriteLocal(string Key, string Value) : JsCommand<Unit> {
    public override string Function => "localStorage.setItem";

    public override object?[] Arguments => [Key, Value];
}
