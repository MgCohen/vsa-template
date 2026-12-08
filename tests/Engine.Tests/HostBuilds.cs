using Tests.Apps;

namespace Engine.Tests;

using Umpire.Kernels;

static class HostBuilds {
    public static IServiceProvider Build(AppHost host, App app, params Module[] modules) =>
        TestComposition.Provider(host, app.Kernel, new AppTypes(new FixedModules(modules), app.GetType().Assembly));
}
