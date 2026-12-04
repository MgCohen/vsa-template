namespace Facts.Infrastructure;

using Umpire.CheckModel;

public interface IModelFacts {
    string? Folder { get; }

    CurrentProject Current { get; }

    string? KernelDefinition { get; }

    IReadOnlyList<string> Kernels { get; }

    ProjectFacts Full();

    IReadOnlyList<string>? BasesOf(string fullName);
}
