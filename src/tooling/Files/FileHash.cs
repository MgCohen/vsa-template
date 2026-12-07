namespace Umpire.IO;

using System.Security.Cryptography;

internal static class FileHash {
    public static string OfText(string text) => Of(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));

    public static string Of(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();
}
