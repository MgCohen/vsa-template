namespace Framework.Tests.Host;

using Umpire.Kernels;
using Umpire.Vsa.Composition;

abstract class VsaTestApp(Func<AppHost> create) : App {
    public override Kernel Kernel { get; } = new VsaKernel();

    public AppHost CreateHost() => create();

    public App Start() =>
        AppBuilder<VsaTestApp>.WithHost(create()).WithModules(new FixedModules()).WithApp(() => this).Run();

    public int RunToEnd() => Start().Completion.GetAwaiter().GetResult();

    public void Stop() => Stop(0);
}
