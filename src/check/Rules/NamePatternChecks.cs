namespace Umpire.Architecture;

internal static class NamePatternChecks {
    internal static string? Expected(this NamePattern pattern, Binding binding) {
        if (!pattern.OfAGroup) {
            return null;
        }
        return pattern.GroupOf(binding.Part) is { } group && binding.Values.TryGetValue(group.Name, out var value)
            ? pattern.Start + value + pattern.End
            : null;
    }

    internal static bool Fits(this NamePattern pattern, Binding binding) {
        var name = NamePattern.Plain(binding.Type.Ref.Name);
        if (pattern.OfAGroup) {
            return pattern.Expected(binding) is not { } expected || name == expected;
        }
        return name.StartsWith(pattern.Start, StringComparison.Ordinal) && name.EndsWith(pattern.End, StringComparison.Ordinal);
    }

    internal static string Fix(this NamePattern pattern, Binding binding) {
        if (pattern.Expected(binding) is { } expected) {
            return expected;
        }
        var name = NamePattern.Plain(binding.Type.Ref.Name);
        var start = name.StartsWith(pattern.Start, StringComparison.Ordinal) ? "" : pattern.Start;
        var end = name.EndsWith(pattern.End, StringComparison.Ordinal) ? "" : pattern.End;
        return start + name + end;
    }
}
