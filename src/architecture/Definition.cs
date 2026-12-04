namespace Umpire.Architecture;

using Umpire.Architecture.Blocks;
using DefinitionRoot = Umpire.Architecture.Blocks.Definition;

public abstract class Definition {
    internal virtual Definition? Packed => null;

    internal void ConfigureAll(DefinitionConfig config) =>
        Levels.Call<Definition, DefinitionConfig>(this, nameof(Configure), config);

    internal void DefineRoots(Part root, Part kernel) =>
        Levels.Call<Definition, Part, Part>(this, nameof(Define), root, kernel);

    internal void DefineKernel(Part kernel) {
        var placers = kernel.Placers;
        kernel.Placers = [GetType()];
        try {
            DefineRoots(new Part(null, "", null) { Placers = [GetType()] }, kernel);
        } finally {
            kernel.Placers = placers;
        }
    }

    internal void AddRules(RuleBook rules) => Levels.Call<Definition, RuleBook>(this, nameof(Rules), rules);

    protected virtual void Configure(DefinitionConfig config) {
        config.Roots.Add<App>();
        config.Roots.Add<DefinitionRoot>();
    }

    protected abstract void Define(Part root, Part kernel);

    protected virtual void Rules(RuleBook rules) { }
}
