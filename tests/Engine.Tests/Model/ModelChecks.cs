namespace StateHelpers;

using Facts.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Model.Infrastructure;
using Umpire.CheckModel;

static class ModelChecks {
    public static IReadOnlyList<ArchCheck> All { get; } =
        Of(new ServiceCollection().AddSingleton<IBlockFolders>(new BlockFolderPort(new BlockFolderSource())));

    public static IReadOnlyList<ArchCheck> Of(IServiceCollection services) {
        foreach (var type in Model.ModelModule.Checks) {
            services.AddSingleton(typeof(ArchCheck), type);
        }
        using var provider = services.BuildServiceProvider();
        return [.. provider.GetServices<ArchCheck>()];
    }
}
