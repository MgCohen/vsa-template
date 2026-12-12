namespace Umpire.Cli.Features.Scaffold.Domain.Setup;

using System.Xml.Linq;

static class XmlText {
    const string DefaultUnit = "  ";

    public static string Unit(XElement root) =>
        root.FirstNode is XText { NextNode: not null } first && LineIndent(first.Value) is { Length: > 0 } indent
            ? indent
            : DefaultUnit;

    public static void AddAtStart(XElement parent, XElement child, string unit) {
        var indent = OwnIndent(parent);
        Indented(child, indent + unit, unit);
        if (parent.IsEmpty) {
            parent.Add(new XText("\n" + indent + unit), child, new XText("\n" + indent));
        } else {
            parent.AddFirst(new XText("\n" + indent + unit), child);
        }
    }

    public static void AddAtEnd(XElement parent, XElement child, string unit) {
        var indent = OwnIndent(parent);
        Indented(child, indent + unit, unit);
        if (parent.LastNode is XText last && LineIndent(last.Value) is string closing) {
            last.Value = last.Value[..(last.Value.Length - closing.Length)] + indent + unit;
            last.AddAfterSelf(child, new XText("\n" + closing));
        } else {
            parent.Add(new XText("\n" + indent + unit), child, new XText("\n" + indent));
        }
    }

    static string OwnIndent(XElement element) =>
        element.PreviousNode is XText before && LineIndent(before.Value) is string indent ? indent : "";

    static string? LineIndent(string text) =>
        string.IsNullOrWhiteSpace(text) && text.LastIndexOf('\n') is var end and >= 0 ? text[(end + 1)..] : null;

    static void Indented(XElement element, string indent, string unit) {
        var children = element.Elements().ToList();
        if (children is []) {
            return;
        }
        foreach (var child in children) {
            child.AddBeforeSelf(new XText("\n" + indent + unit));
            Indented(child, indent + unit, unit);
        }
        element.Add(new XText("\n" + indent));
    }
}
