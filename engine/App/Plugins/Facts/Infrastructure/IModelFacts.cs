namespace Facts.Infrastructure;

using Umpire.CheckModel;

public interface IModelFacts {
    string? Folder { get; }

    CurrentProject Current { get; }

    string? KernelArchitecture { get; }

    IReadOnlyDictionary<TypeName, IReadOnlyList<TypeName>> ExternalBasesOf(Snapshot full);

    Snapshot Full();
}
