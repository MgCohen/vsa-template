namespace Model;

using Microsoft.Extensions.DependencyInjection;
using Model.Infrastructure;
using Umpire.CheckModel;
using Umpire.Kernels;
using Umpire.Utility;

public sealed class ModelModule : Module {
    static readonly Type[] runOrder = [
        typeof(DataCheck), typeof(LocationCheck), typeof(ContentCheck), typeof(AreCheck), typeof(ReferenceCheck),
        typeof(BlockPlaceCheck),
    ];

    public static IReadOnlyList<Type> Checks { get; } = [
        .. LoadedTypes.Of(typeof(ArchCheck).Assembly).Where(IsCheck)
            .OrderBy(RankOf).ThenBy(type => type.FullName, StringComparer.Ordinal),
    ];

    protected override void Configure(IServiceCollection services) {
        services.AddSingleton<CompileChecks>();
        services.AddSingleton<IBlockFolders, BlockFolderPort>();
        foreach (var check in Checks) {
            services.AddSingleton(typeof(ArchCheck), check);
        }
    }

    static bool IsCheck(Type type) => type.IsSubclassOf(typeof(ArchCheck)) && !type.IsAbstract;

    static int RankOf(Type type) => Array.IndexOf(runOrder, type) is var rank and >= 0 ? rank : runOrder.Length;
}
