namespace Umpire.Serialization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umpire.Kernels;

static class SerializerServiceCollectionExtensions {
    public static IServiceCollection AddSerializer(this IServiceCollection services, AppTypes types) {
        foreach (var converter in types.Declared().Where(type => type.IsSubclassOf(typeof(Converter)))) {
            services.AddSingleton(typeof(Converter), converter);
        }
        services.TryAddSingleton<ISerializer, Serializer>();
        return services;
    }
}
