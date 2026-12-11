namespace Composition.Tests.Pipeline;

using System.Reflection;
using System.Reflection.Emit;
using Umpire.Markers;
using Umpire.Messages.Contracts;

public static class MarkerOnlyAssembly {
    public const string ClosedName = "MarkerOnly.ClosedMarkerHandler";

    public const string OpenName = "MarkerOnly.OpenMarkerHandler`1";

    public static Assembly WithClosedHandlerOf(Type message) {
        var module = NewModule();
        var handler = module.DefineType(ClosedName, TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class);
        handler.AddInterfaceImplementation(typeof(IHandler<>).MakeGenericType(message));
        handler.DefineDefaultConstructor(MethodAttributes.Public);
        handler.CreateType();
        return module.Assembly;
    }

    public static Assembly WithOpenAutoRegisteredHandler() {
        var module = NewModule();
        var handler = module.DefineType(OpenName, TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class);
        var message = handler.DefineGenericParameters("TMessage")[0];
        message.SetGenericParameterAttributes(GenericParameterAttributes.ReferenceTypeConstraint);
        handler.AddInterfaceImplementation(typeof(IHandler<>).MakeGenericType(message));
        handler.SetCustomAttribute(new CustomAttributeBuilder(
            typeof(AutoRegisterAttribute).GetConstructor([typeof(Lifetime)])!, [Lifetime.Scoped]));
        handler.DefineDefaultConstructor(MethodAttributes.Public);
        handler.CreateType();
        return module.Assembly;
    }

    static ModuleBuilder NewModule() {
        var name = new AssemblyName($"MarkerOnly{Guid.NewGuid():N}");
        return AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.Run).DefineDynamicModule(name.Name!);
    }
}
