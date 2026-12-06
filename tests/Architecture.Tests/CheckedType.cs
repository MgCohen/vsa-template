namespace EngineCore.Tests;

using Umpire.CheckModel;

sealed record CheckedType(TypeName Name, string File, Instance? Instance) {
    public string Project => Name.Assembly;

    public bool IsUnmapped => Instance is null;
}
