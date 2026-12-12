namespace Umpire.Serialization;

using Umpire.Kernels;

sealed class SerializerContext(Type baseType, AppTypes types, IFormat format) {
    public Type Base { get; } = baseType;

    public AppTypes Types { get; } = types;

    public IFormat Format { get; } = format;

    public string? Key { get; set; }

    public object? Content { get; set; }

    public Func<Type, bool>? Accepts { get; set; }
}
