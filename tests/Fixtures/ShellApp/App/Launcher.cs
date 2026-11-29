namespace ShellApp.Host;

using Umpire.Kernels;

public abstract class Launcher<TKernel> : IAppEntry<TKernel> where TKernel : Kernel, new() {
    public IApp Run(AppHost host) => AppBuilder<LauncherApp>.WithHost(host).Run();

    sealed class LauncherApp : App<TKernel>;
}
