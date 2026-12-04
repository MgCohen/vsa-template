namespace Facts.Infrastructure;

using Umpire.CheckModel;

public interface IModelFacts {
    string? Folder { get; }

    CurrentProject Current { get; }

    string? KernelArchitecture { get; }

    IReadOnlyList<string> Kernels { get; }

    Snapshot Full();

    IReadOnlyList<string>? BasesOf(string fullName);
}
