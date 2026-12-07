namespace Umpire.Engine.Polyfills;

using System.Security.Cryptography;
using System.Text;

// The helpers that the package Polyfill does not give. The newer .NET APIs come from that package.
static class PlatformPolyfills {
    public static string Sha256Hex(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    public static string Sha256Hex(Stream stream) => Convert.ToHexString(SHA256.HashData(stream));

    public static void MoveOver(string source, string destination) {
        try {
            File.Move(source, destination);
        } catch (IOException) when (File.Exists(destination)) {
            File.Replace(source, destination, null);
        }
    }

    public static string CommandLine(IEnumerable<string> arguments) => string.Join(" ", arguments.Select(Quoted));

    static string Quoted(string argument) {
        if (argument.Length > 0 && argument.IndexOfAny([' ', '\t', '\n', '\v', '"']) < 0) {
            return argument;
        }
        var text = new StringBuilder("\"");
        for (var at = 0; at < argument.Length; at++) {
            var slashes = 0;
            while (at < argument.Length && argument[at] == '\\') {
                slashes++;
                at++;
            }
            if (at == argument.Length) {
                text.Append('\\', slashes * 2);
            } else if (argument[at] == '"') {
                text.Append('\\', (slashes * 2) + 1).Append('"');
            } else {
                text.Append('\\', slashes).Append(argument[at]);
            }
        }
        return text.Append('"').ToString();
    }
}
