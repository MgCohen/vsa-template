namespace Umpire.Vsa.Infrastructure;

using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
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
        new(folder, Extension, nameOf, entity => serializer.ToJson(entity), text => EntityOf<T, TId>(serializer, text));

    static T EntityOf<T, TId>(ISerializer serializer, string text)
        where T : Entity<TId>
        where TId : notnull {
        var read = ReadJson<T>(serializer, text);
        if (read.Error is { } error) {
            throw new FormatException(error.Message);
        }
        if (EqualityComparer<TId>.Default.Equals(read.Value.Id, default!)) {
            throw new FormatException(
                "the entity has the default Id. Give the entity a public constructor with a parameter for each property, for example a record.");
        }
        return read.Value;
    }

    static Result<T> ReadJson<T>(ISerializer serializer, string text) {
        try {
            return serializer.FromJson<T>(text);
        } catch (JsonException e) {
            throw new FormatException(e.Message, e);
        }
    }
}
