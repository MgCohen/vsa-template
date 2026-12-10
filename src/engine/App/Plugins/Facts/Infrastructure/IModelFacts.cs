namespace Facts.Infrastructure;

using Umpire.CheckModel;

public interface IModelFacts {
    string? Folder { get; }

    ProjectFacts Current { get; }

    string? KernelDefinition { get; }

    IReadOnlyList<string> Kernels { get; }

    ProjectFacts Full();

    ProjectFacts Library(string root, Func<string, string> pathOf);
}
