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
        AddBehaviourGetters(handler);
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
        AddBehaviourGetters(handler);
        handler.DefineDefaultConstructor(MethodAttributes.Public);
        handler.CreateType();
        return module.Assembly;
    }

    static void AddBehaviourGetters(TypeBuilder handler) {
        var scope = Getter(handler, nameof(IBehaviour.Scope), typeof(TriggerScope?));
        var noScope = scope.DeclareLocal(typeof(TriggerScope?));
        scope.Emit(OpCodes.Ldloca_S, noScope);
        scope.Emit(OpCodes.Initobj, typeof(TriggerScope?));
        scope.Emit(OpCodes.Ldloc, noScope);
        scope.Emit(OpCodes.Ret);
        var priority = Getter(handler, nameof(IBehaviour.Priority), typeof(int));
        priority.Emit(OpCodes.Ldc_I4_0);
        priority.Emit(OpCodes.Ret);
    }

    static ILGenerator Getter(TypeBuilder handler, string property, Type type) {
        var getter = handler.DefineMethod(
            $"get_{property}",
            MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.HideBySig
                | MethodAttributes.NewSlot | MethodAttributes.SpecialName,
            type,
            Type.EmptyTypes);
        handler.DefineMethodOverride(getter, typeof(IBehaviour).GetProperty(property)!.GetMethod!);
        return getter.GetILGenerator();
    }

    static ModuleBuilder NewModule() {
        var name = new AssemblyName($"MarkerOnly{Guid.NewGuid():N}");
        return AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.Run).DefineDynamicModule(name.Name!);
    }
}
