namespace ViewKit.Presenters;

using Umpire.Vsa.Presenters;

public readonly struct Op {
    readonly OpState? state;

    internal Op(OpState state) {
        this.state = state;
    }

    public bool Busy => state?.Busy ?? false;

    public string? Error => state?.Error;

    public bool Failed => Error is not null;
}
