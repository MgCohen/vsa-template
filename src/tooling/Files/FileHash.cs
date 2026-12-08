namespace Umpire.IO;

using System.Security.Cryptography;
using System.Text;

internal static class FileHash {
    public static string OfText(string text) => OfBytes(Encoding.UTF8.GetBytes(text));

    public static string OfBytes(byte[] bytes) => Hex(SHA256.HashData(bytes));

    public static string OfFile(string file) {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Hex(SHA256.HashData(stream));
    }

    static string Hex(byte[] hash) => Convert.ToHexString(hash);
}
