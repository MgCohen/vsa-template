namespace Umpire.Architecture;

using System.Collections;
using System.Reflection;

internal sealed record TagField(
    string Name, ParameterInfo Parameter, PropertyInfo? Property, Type Element, bool IsList) {
    public bool HasForm => TagText.HasForm(Element) && Property is not null;

    public bool IsNullable => !Parameter.ParameterType.IsValueType && NullFlags(Parameter).Contains((byte)2);

    public static TagField Of(Type tag, ParameterInfo parameter) {
        var type = parameter.ParameterType;
        var element = ElementOf(type);
        var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
        var property = tag.GetProperty(parameter.Name!, flags);
        return new TagField(TagNames.Of(parameter.Name!), parameter, property, element ?? type, element is not null);
    }

    public IEnumerable<string> Write(ITag tag) {
        var value = Property!.GetValue(tag);
        var values = IsList ? ((IEnumerable?)value ?? Array.Empty<object>()).Cast<object?>() : [value];
        return values.Select(TagText.Write);
    }

    public object Read(IReadOnlyList<TagText.Token> tokens) {
        if (!IsList) {
            return tokens.Count == 1
                ? TagText.Read(tokens[0], Element)
                : throw new FormatException($"the field {Name} has {tokens.Count} values");
        }
        var values = Array.CreateInstance(Element, tokens.Count);
        for (var i = 0; i < tokens.Count; i++) {
            values.SetValue(TagText.Read(tokens[i], Element), i);
        }
        if (Parameter.ParameterType.IsArray) {
            return values;
        }
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Element))!;
        foreach (var value in values) {
            list.Add(value);
        }
        return list;
    }

    static IReadOnlyList<byte> NullFlags(ParameterInfo parameter) =>
        Flags(parameter.CustomAttributes, "NullableAttribute")
        ?? (ContextFlag(parameter.Member) is { } flag ? [flag] : []);

    static byte? ContextFlag(MemberInfo? member) {
        for (; member is not null; member = member.DeclaringType) {
            if (Flags(member.CustomAttributes, "NullableContextAttribute") is { Length: > 0 } flags) {
                return flags[0];
            }
        }
        return null;
    }

    static byte[]? Flags(IEnumerable<CustomAttributeData> attributes, string name) {
        var attribute = attributes.FirstOrDefault(a => a.AttributeType.Name == name);
        var argument = attribute?.ConstructorArguments.FirstOrDefault();
        return argument?.Value switch {
            byte flag => [flag],
            IEnumerable<CustomAttributeTypedArgument> flags => [.. flags.Select(f => (byte)f.Value!)],
            _ => null,
        };
    }

    static Type? ElementOf(Type type) {
        if (type.IsArray) {
            return type.GetElementType();
        }
        if (type == typeof(string) || !type.IsGenericType || type.GetGenericArguments().Length != 1) {
            return null;
        }
        var element = type.GetGenericArguments()[0];
        return type.IsAssignableFrom(typeof(List<>).MakeGenericType(element)) ? element : null;
    }
}
