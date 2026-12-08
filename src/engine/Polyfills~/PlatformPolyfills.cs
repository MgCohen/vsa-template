namespace Umpire.Engine.Polyfills;

using System.Security.Cryptography;

// The helpers that the package Polyfill does not give. The newer .NET APIs come from that package.
static class PlatformPolyfills {
    public static string Sha256Hex(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    public static string Sha256Hex(Stream stream) => Convert.ToHexString(SHA256.HashData(stream));
}
