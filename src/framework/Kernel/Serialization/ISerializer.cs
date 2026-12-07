namespace Umpire.Serialization;

using Umpire.Messages.Contracts;

interface ISerializer {
    Result<T> From<T, TFormat>(object? content) where TFormat : IFormat;

    Result<Type> Find<T>(string? key);
}
