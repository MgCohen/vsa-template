namespace Umpire.Vsa.Infrastructure;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Vsa.Domain;

public static class JsonRepositoryServiceCollectionExtensions {
    const string Extension = ".json";

    public static IServiceCollection AddJsonRepository<T, TId>(
        this IServiceCollection services, string folder, Func<TId, string> nameOf)
        where T : Entity<TId>
        where TId : notnull =>
        services.AddScoped<IRepository<T, TId>>(_ =>
            new JsonFileRepository<T, TId>(folder, Extension, nameOf, EntityJson.Write, EntityJson.Read<T>, checksFileName: true));
}
