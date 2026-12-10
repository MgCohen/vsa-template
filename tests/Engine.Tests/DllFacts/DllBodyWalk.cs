namespace Facts.Infrastructure;

using System.Reflection;
using System.Reflection.Metadata.Ecma335;
using Facts.Domain.Shared.Dll;

sealed class DllBodyWalk(DllContext context, UseList uses) {
    public void Walk(Type type) {
        foreach (var method in Bodies(type)) {
            Read(method);
        }
        foreach (var nested in Hidden(type)) {
            WalkHidden(nested);
        }
    }

    void WalkHidden(Type type) {
        foreach (var field in ReflectionFlags.Safe(() => type.GetFields(ReflectionFlags.Declared), [])) {
            var shape = ReflectionFlags.Safe<DllShape?>(() => ReflectionShapes.Of(field.FieldType), null);
            uses.Add(shape?.Types ?? []);
        }
        foreach (var method in Bodies(type)) {
            Read(method);
        }
        foreach (var nested in Hidden(type)) {
            WalkHidden(nested);
        }
    }

    static IEnumerable<MethodBase> Bodies(Type type) =>
        ReflectionFlags.Safe(() => type.GetMethods(ReflectionFlags.Declared), []).Cast<MethodBase>()
            .Concat(ReflectionFlags.Safe(() => type.GetConstructors(ReflectionFlags.Declared), []))
            .Where(m => ReflectionFlags.IsCompilerName(m.Name) || !ReflectionFlags.IsCompilerMade(m));

    static IEnumerable<Type> Hidden(Type type) =>
        ReflectionFlags.Safe(() => type.GetNestedTypes(ReflectionFlags.Declared), []).Where(t => ReflectionFlags.IsCompilerName(t.Name));

    void Read(MethodBase method) {
        var handle = MetadataTokens.MethodDefinitionHandle(method.MetadataToken);
        uses.Add(context.Bodies.Of(handle), context.Symbols.PointsOf(handle));
    }
}
