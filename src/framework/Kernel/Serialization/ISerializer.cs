namespace Umpire.Serialization;

using Umpire.Messages.Contracts;

interface ISerializer {
    Result<T> From<T>(object? content, IFormat format);
}
