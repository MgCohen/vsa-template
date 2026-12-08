namespace Umpire.IO;

using System.Text;
using System.Xml;
using System.Xml.Linq;

internal static class XmlFile {
    const LoadOptions KeepLayout = LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo;

    public static XDocument? Parse(string? text) {
        if (text is null) {
            return null;
        }
        try {
            return XDocument.Parse(text, KeepLayout);
        } catch (XmlException) {
            return null;
        }
    }

    public static XDocument? Load(string file) => File.Exists(file) ? Parse(File.ReadAllText(file)) : null;

    public static string Text(XDocument document) {
        var settings = new XmlWriterSettings {
            OmitXmlDeclaration = document.Declaration is null,
            Encoding = new UTF8Encoding(false),
            NewLineChars = "\n",
            NewLineHandling = NewLineHandling.Replace,
        };
        using var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, settings)) {
            document.Save(writer);
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
