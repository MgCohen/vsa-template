namespace Engine.Tests;

using Umpire.Vsa.Definition;

public sealed class NamedDefinition(string name) : VsaDefinition {
    public string Name { get; } = name;
}
