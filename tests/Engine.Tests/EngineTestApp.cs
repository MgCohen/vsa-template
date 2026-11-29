namespace Engine.Tests;

using Umpire.Kernels;
using Umpire.Vsa.Composition;

sealed class EngineTestApp(params Module[] modules) : App {
    public override Kernel Kernel { get; } = new VsaKernel();

    public EngineBuild Build() {
        var host = new EngineTestHost();
        return new EngineBuild(host, HostBuilds.Build(host, this, modules));
    }
}
