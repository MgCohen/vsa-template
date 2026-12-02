namespace Umpire.Kernels;

public sealed class NoSettings : ISettingsProvider {
    public TSettings? Get<TSettings>(Module module) where TSettings : class, new() => null;
}
