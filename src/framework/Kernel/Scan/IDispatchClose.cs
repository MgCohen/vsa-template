namespace Umpire.Kernels;

internal interface IDispatchClose {
    Type Message { get; }

    IReadOnlyList<Type> ClosedServices { get; }
}
