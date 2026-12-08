using Tests.Apps;

namespace Composition.Tests;

using Umpire.Kernels;
using Umpire.Vsa.Composition;

public sealed class LocalApp<THost>(params Module[] modules) where THost : LocalHost, new() {
    volatile RunApp? running;

    public THost Host { get; private set; } = new();

    public AppState State => running?.State ?? AppState.Stopped;

    public App Start() {
        Host = new THost();
        var app = new RunApp();
        app.Start(Host, TestComposition.Provider(Host, new VsaKernel(), new AppTypes(new FixedModules([.. modules]))));
        return running = app;
    }

    public void Stop() => running?.Stop();
}
