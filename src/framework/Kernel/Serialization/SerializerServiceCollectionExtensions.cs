namespace Umpire.Serialization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umpire.Kernels;
using Umpire.Messages.Handlers;

static class SerializerServiceCollectionExtensions {
    public static IServiceCollection AddSerializer(this IServiceCollection services, AppTypes types) {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IFormat, JsonFormat>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<Converter, RequestConverter>());
        services.TryAddSingleton<HandledMessages>();
        foreach (var type in types.Declared()) {
            if (type.IsSubclassOf(typeof(Converter))) {
                services.TryAddEnumerable(ServiceDescriptor.Singleton(typeof(Converter), type));
            } else if (typeof(IFormat).IsAssignableFrom(type)) {
                services.TryAddEnumerable(ServiceDescriptor.Singleton(typeof(IFormat), type));
            }
        }
        services.TryAddSingleton<ISerializer, Serializer>();
        return services;
    }
}
