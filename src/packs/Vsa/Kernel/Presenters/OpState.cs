namespace Umpire.Vsa.Presenters;

sealed class OpState {
    public bool Busy { get; set; }
    public string? Error { get; set; }
}
