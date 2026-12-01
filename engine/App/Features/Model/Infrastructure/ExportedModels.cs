namespace Model.Infrastructure;

using Umpire.CheckModel;

// The definition and the block settings of ExportModel, in memory for CheckModel of the same job, by state folder.
// No definition.json or block.json is written. Step 4 reads State/ in place of this store.
public sealed class ExportedModels {
    readonly Dictionary<string, ExportedModel> models = new(StringComparer.OrdinalIgnoreCase);

    public void Add(string state, Definition definition, BlockSettings settings) =>
        models[BlockPath.Full(state)] = new ExportedModel(definition, settings);

    public ExportedModel? Of(string state) => models.TryGetValue(BlockPath.Full(state), out var model) ? model : null;
}
