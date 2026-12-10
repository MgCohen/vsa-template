namespace Facts.Infrastructure;

using Facts.Domain.Shared;

static class DllTypeParameters {
    const string ValueType = "System.ValueType";

    public static IEnumerable<TypeName> LimitTypes(Type parameter) {
        var isStruct = parameter.GenericParameterAttributes.HasFlag(System.Reflection.GenericParameterAttributes.NotNullableValueTypeConstraint);
        return ReflectionFlags.Safe(() => parameter.GetGenericParameterConstraints(), [])
            .Where(t => !(isStruct && t.FullName == ValueType))
            .SelectMany(t => ReflectionShapes.Of(t).Types);
    }
}
