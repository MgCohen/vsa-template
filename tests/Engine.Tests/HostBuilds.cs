namespace Engine.Tests;

using Umpire.Config;
using Umpire.Kernels;

static class HostBuilds {
    public static IServiceProvider Build(AppHost host, App app, params Module[] modules) {
        var services = host.NewServices();
        new Composer(app.Kernel, new AppTypes(new FixedModules(modules), app.GetType().Assembly), host.ReadArguments(),
                [new UmpireConfigSettings(UmpireConfig.In(AppContext.BaseDirectory))])
            .Then(new HostStep(host))
            .Compose(services);
        return host.NewProvider(services);
    }
}
