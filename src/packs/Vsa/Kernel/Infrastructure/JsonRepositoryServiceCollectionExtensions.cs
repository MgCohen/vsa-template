namespace Umpire.Vsa.Infrastructure;

using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Serialization;
using Umpire.Vsa.Domain;

public static class JsonRepositoryServiceCollectionExtensions {
    const string Extension = ".json";

    public static IServiceCollection AddJsonRepository<T, TId>(
        this IServiceCollection services, string folder, Func<TId, string> nameOf)
        where T : Entity<TId>
        where TId : notnull =>
        services.AddScoped<IRepository<T, TId>>(provider => JsonRepositoryOf<T, TId>(
            provider.GetRequiredService<ISerializer>(), folder, nameOf));

    static JsonFileRepository<T, TId> JsonRepositoryOf<T, TId>(ISerializer serializer, string folder, Func<TId, string> nameOf)
        where T : Entity<TId>
        where TId : notnull =>
        new(folder, Extension, nameOf, entity => serializer.ToJson(entity), text => ReadOrNull<T>(serializer, text));

    static T? ReadOrNull<T>(ISerializer serializer, string text) where T : class {
        try {
            return serializer.FromJson<T>(text) is { Error: null } read ? read.Value : null;
        } catch (JsonException) {
            return null;
        }
    }
}
