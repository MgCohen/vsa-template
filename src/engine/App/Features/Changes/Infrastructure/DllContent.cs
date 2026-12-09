namespace Changes.Infrastructure;

using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Umpire.IO;

public static class DllContent {
    const int PeHeaderPointer = 0x3C;
    const int CoffTimeStamp = 8;
    const int DebugEntrySize = 28;
    const int DebugEntryTimeStamp = 4;
    const int DebugEntryDataSize = 16;
    const int DebugEntryDataPointer = 24;

    public static string Hash(string file) {
        try {
            if (!File.Exists(file)) {
                return "";
            }
            var bytes = File.ReadAllBytes(file);
            return FileHash.OfBytes(WithNoBuildIds(bytes));
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return Guid.NewGuid().ToString();
        }
    }

    public static byte[] WithNoBuildIds(byte[] dll) {
        var copy = (byte[])dll.Clone();
        try {
            using var reader = new PEReader(new MemoryStream(dll));
            var headers = reader.PEHeaders;
            Clear(copy, BitConverter.ToInt32(dll, PeHeaderPointer) + CoffTimeStamp, sizeof(int));
            ClearDebugEntries(copy, headers);
            if (headers.MetadataSize > 0) {
                var metadata = reader.GetMetadataReader();
                ClearAll(copy, metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToByteArray(),
                    headers.MetadataStartOffset, headers.MetadataSize);
            }
            return copy;
        } catch (Exception e) when (e is BadImageFormatException or InvalidOperationException or ArgumentException) {
            return dll;
        }
    }

    static void ClearDebugEntries(byte[] copy, PEHeaders headers) {
        var table = headers.PEHeader?.DebugTableDirectory;
        if (table is not { Size: > 0 } directory || !headers.TryGetDirectoryOffset(directory, out var start)) {
            return;
        }
        for (var entry = start; entry + DebugEntrySize <= start + directory.Size; entry += DebugEntrySize) {
            Clear(copy, entry + DebugEntryTimeStamp, sizeof(int));
            var data = BitConverter.ToInt32(copy, entry + DebugEntryDataPointer);
            Clear(copy, data, BitConverter.ToInt32(copy, entry + DebugEntryDataSize));
        }
    }

    static void ClearAll(byte[] copy, byte[] value, int start, int length) {
        var end = Math.Min(copy.Length, start + length) - value.Length;
        for (var at = start; at <= end; at++) {
            if (Matches(copy, value, at)) {
                Clear(copy, at, value.Length);
                at += value.Length - 1;
            }
        }
    }

    static bool Matches(byte[] bytes, byte[] value, int at) {
        for (var i = 0; i < value.Length; i++) {
            if (bytes[at + i] != value[i]) {
                return false;
            }
        }
        return true;
    }

    static void Clear(byte[] bytes, int start, int length) {
        if (start < 0 || length <= 0 || start + length > bytes.Length) {
            return;
        }
        Array.Clear(bytes, start, length);
    }
}
