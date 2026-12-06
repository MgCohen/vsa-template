namespace CheckModel.Tests;

using Umpire.Architecture;
using Umpire.CheckModel;

static class CheckInputs {
    public static Instance? InstanceOf(this CheckInput input, Umpire.CheckModel.TypeName name) =>
        input.Model.Map.Of(new TypeRef(name.FullName, name.Assembly));
}
