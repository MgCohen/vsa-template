namespace Umpire.Serialization;

using Umpire.Messages.Contracts;

interface ISerializer {
    Result<T> From<T, TFormat>(object? content) where TFormat : IFormat;

    object To<T, TFormat>(T value) where TFormat : IFormat;

    Result<Type> Find<T>(string? key);
}
