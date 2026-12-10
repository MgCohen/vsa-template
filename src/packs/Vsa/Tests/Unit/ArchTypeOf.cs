namespace Umpire.Architecture;

using System.Reflection;
using System.Runtime.CompilerServices;
using Umpire.Utility;

static class ArchTypeOf {
    const string PlainAssembly = "PlainAssembly";

    const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    public static SourceType InOwnFile(Type type, string file) => new(
        new ArchType(RefOf(type), Tags(type), [.. Relations(type)]), [file]) { IsNested = false };

    public static SourceType Plain(string name, string file) => new(
        new ArchType(new TypeRef(name, PlainAssembly), new TagSet<TypeTag>().Add(TypeTag.Kind.Class).ToReadOnly(), []), [file]);

    public static IEnumerable<ArchType> Chain(Type type) => Inherited(type)
        .Select(inherited => new ArchType(RefOf(inherited), new TagSet<TypeTag>().ToReadOnly(), [.. BaseRelation(inherited)]));

    static IReadOnlyTagSet<TypeTag> Tags(Type type) {
        var tags = new TagSet<TypeTag>().Add(KindOf(type));
        AddIf(tags, type.IsAbstract && !type.IsSealed, new TypeTag.Abstract());
        AddIf(tags, type is { IsClass: true, IsAbstract: true, IsSealed: true }, new TypeTag.Static());
        AddIf(tags, type is { IsClass: true, IsSealed: true, IsAbstract: false } && !IsDelegate(type), new TypeTag.Sealed());
        AddIf(tags, IsRecord(type), new TypeTag.Record());
        var mutable = MutableMembers(type).ToList();
        AddIf(tags, mutable.Count > 0, new TypeTag.Mutable(mutable));
        return tags.ToReadOnly();
    }

    static TypeTag.Kind KindOf(Type type) =>
        type.IsInterface ? TypeTag.Kind.Interface
        : type.IsEnum ? TypeTag.Kind.Enum
        : IsDelegate(type) ? TypeTag.Kind.Delegate
        : type.IsValueType ? TypeTag.Kind.Struct
        : TypeTag.Kind.Class;

    static void AddIf(TagSet<TypeTag> tags, bool condition, TypeTag tag) {
        if (condition) {
            tags.Add(tag);
        }
    }

    static IEnumerable<Relation> Relations(Type type) => BaseRelation(type)
        .Concat(type.GetInterfaces().Select(i => Link(RelationKind.Implements, i, ArgumentsOf(i))))
        .Concat(Targets(type, Mentions(type)).Select(t => Link(RelationKind.Mention, t, [])))
        .Concat(Targets(type, Referenced(type)).Select(t => Link(RelationKind.Use, t, [])))
        .Concat(AttributesOf(type.GetCustomAttributesData()).Select(a => Link(RelationKind.Attribute, a, [])))
        .Concat(AttributesOf(type.GetMembers(Declared).SelectMany(m => m.GetCustomAttributesData()))
            .Select(a => Link(RelationKind.MemberAttribute, a, [])));

    static IEnumerable<Relation> BaseRelation(Type type) =>
        type.BaseType is { } baseType && baseType != typeof(object) ? [Link(RelationKind.Base, baseType, ArgumentsOf(baseType))] : [];

    static Relation Link(RelationKind kind, Type target, IReadOnlyList<TypeRef> arguments) => new(kind, RefOf(target), arguments);

    static IReadOnlyList<TypeRef> ArgumentsOf(Type type) => type.IsGenericType ? [.. type.GetGenericArguments().Select(RefOf)] : [];

    static IEnumerable<Type> Targets(Type type, IEnumerable<Type> found) =>
        found.Where(t => t != type).GroupBy(NameOf).Select(group => group.First());

    static IEnumerable<Type> AttributesOf(IEnumerable<CustomAttributeData> attributes) => attributes
        .SelectMany(a => new[] { a.AttributeType }.Concat(Inherited(a.AttributeType)))
        .GroupBy(NameOf)
        .Select(group => group.First());

    static IEnumerable<string> MutableMembers(Type type) => type.IsEnum ? [] : type.GetFields(Declared)
        .Where(f => !f.IsInitOnly && !f.IsLiteral && !CompilerNames.IsGenerated(f.Name))
        .Select(f => f.Name)
        .Concat(type.GetProperties(Declared).Where(IsSettable).Select(p => p.Name));

    static bool IsRecord(Type type) => type.IsClass
        ? type.GetMethod("<Clone>$", Declared) is not null
        : type.IsValueType && type.GetMethod("PrintMembers", Declared, null, [typeof(System.Text.StringBuilder)], null) is not null;

    static bool IsSettable(PropertyInfo property) =>
        property.SetMethod is { } set && set.ReturnParameter.GetRequiredCustomModifiers().All(m => m.Name != "IsExternalInit");

    static IEnumerable<Type> Inherited(Type type) {
        var current = type.GetTypeInfo().BaseType;
        while (current is not null && current != typeof(object)) {
            yield return current;
            current = current.BaseType;
        }
    }

    static IEnumerable<Type> DirectBases(Type type) {
        var inherited = type.BaseType?.GetInterfaces() ?? [];
        var own = type.GetInterfaces().Where(i => !inherited.Contains(i));
        return type.BaseType is { } baseType ? new[] { baseType }.Concat(own) : own;
    }

    static IEnumerable<Type> Mentions(Type type) => DirectBases(type)
        .Concat(type.GetFields(Declared).Select(f => f.FieldType))
        .Concat(type.GetProperties(Declared).Select(p => p.PropertyType))
        .Concat(type.GetConstructors(Declared).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType))
        .Concat(type.GetMethods(Declared).SelectMany(Signature))
        .SelectMany(Expand);

    static IEnumerable<Type> Referenced(Type type) => DirectBases(type)
        .Concat(type.GetFields(Declared).Where(IsWritten).Select(f => f.FieldType))
        .Concat(type.GetProperties(Declared).Where(IsWritten).Select(p => p.PropertyType))
        .Concat(type.GetConstructors(Declared).Where(IsWritten).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType))
        .Concat(type.GetMethods(Declared).Where(IsWritten).SelectMany(Signature))
        .SelectMany(Expand);

    static bool IsWritten(MemberInfo member) => !member.IsDefined(typeof(CompilerGeneratedAttribute), false);

    static bool IsDelegate(Type type) => type.IsClass && typeof(MulticastDelegate).IsAssignableFrom(type);

    static IEnumerable<Type> Signature(MethodInfo method) =>
        method.GetParameters().Select(p => p.ParameterType).Append(method.ReturnType);

    static IEnumerable<Type> Expand(Type type) {
        if (type.HasElementType && type.GetElementType() is { } element) {
            return Expand(element);
        }
        return type.IsGenericType ? new[] { type }.Concat(type.GetGenericArguments().SelectMany(Expand)) : [type];
    }

    static TypeRef RefOf(Type type) {
        var open = Open(type);
        return new TypeRef(NameOf(open), open.Assembly.GetName().Name ?? PlainAssembly);
    }

    static Type Open(Type type) => type.IsGenericType && !type.IsGenericTypeDefinition ? type.GetGenericTypeDefinition() : type;

    static string NameOf(Type type) {
        var open = Open(type);
        return open.FullName ?? open.Name;
    }
}
