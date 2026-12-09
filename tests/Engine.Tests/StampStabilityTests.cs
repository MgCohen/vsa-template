using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Changes.Domain.Shared;
using Changes.Infrastructure;
using CheckModel.Tests;
using Facts.Infrastructure.Json;
using Tests.Shared;
using Umpire.CheckModel;
using Umpire.IO;

namespace Engine.Tests;

public sealed class StampStabilityTests {
    const int PeHeaderPointer = 0x3C;
    const int CoffTimeStamp = 8;
    const int DebugEntrySize = 28;
    const int DebugEntryTimeStamp = 4;

    [Test]
    public void A_change_in_the_facts_of_a_referenced_block_changes_the_inputs() {
        var root = TempFolder.Create();
        try {
            var block = ThreeBlocks(root);
            var before = FactsOf(block, root);

            WriteFacts(root, "Lib", "Lib.Other, Other");

            Assert.That(FactsOf(block, root), Is.Not.EqualTo(before));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_change_in_the_facts_of_an_unrelated_block_does_not_change_the_inputs() {
        var root = TempFolder.Create();
        try {
            var block = ThreeBlocks(root);
            var before = FactsOf(block, root);

            WriteFacts(root, "Other", "Other.Item, Lib");

            Assert.That(FactsOf(block, root), Is.EqualTo(before));
            Assert.That(before.Select(f => f.Name), Is.EqualTo(new[] { "App.facts.json", "Lib.facts.json" }));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void The_check_loads_the_facts_of_the_referenced_blocks_and_not_of_an_unrelated_block() {
        var root = TempFolder.Create();
        try {
            var block = ThreeBlocks(root);
            var state = Path.Combine(root, "State");
            SampleState.Save(state, TempState.Definition, Samples.Layers);

            var input = new StateInput(block) { Selected = TempState.Definition };
            var app = StateModel.Load(StateFiles.At(state, root), input);

            var projects = app.Model.Inputs.Facts.Select(facts => facts.ProjectFacts.Project).Distinct().Order();
            Assert.That(projects, Is.EqualTo(new[] { "App", "Lib" }));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_facts_file_that_cannot_be_read_changes_the_inputs() {
        var root = TempFolder.Create();
        try {
            var block = ThreeBlocks(root);
            var before = FactsOf(block, root);

            SafeFile.Write(Path.Combine(root, "State", "Facts", "Broken.facts.json"), "{", touches: true);

            Assert.That(FactsOf(block, root), Is.Not.EqualTo(before));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_dll_with_other_build_ids_gives_the_same_stamp_hash() {
        var root = TempFolder.Create();
        try {
            var original = typeof(StampInputs).Assembly.Location;
            var other = Path.Combine(root, "Other.dll");
            File.WriteAllBytes(other, WithOtherBuildIds(File.ReadAllBytes(original)));

            Assert.That(FileContent.Hash(other), Is.Not.EqualTo(FileContent.Hash(original)));
            Assert.That(DllContent.Hash(other), Is.EqualTo(DllContent.Hash(original)));
        } finally {
            TempFolder.Delete(root);
        }
    }

    [Test]
    public void A_dll_with_other_code_gives_another_stamp_hash() {
        var root = TempFolder.Create();
        try {
            var original = typeof(StampInputs).Assembly.Location;
            var bytes = File.ReadAllBytes(original);
            bytes[LastCodeByteOfAMethod(bytes)] ^= 0xFF;
            var other = Path.Combine(root, "Other.dll");
            File.WriteAllBytes(other, bytes);

            Assert.That(DllContent.Hash(other), Is.Not.EqualTo(DllContent.Hash(original)));
        } finally {
            TempFolder.Delete(root);
        }
    }

    static IReadOnlyList<StampInput> FactsOf(string block, string root) {
        var state = Path.Combine(root, "State");
        var scope = StampScope.Of(block, state, Path.Combine(state, "Stamps"), root, []);
        return scope.Read(null, StampFiles.In(new JsonFiles([]), scope.Folder)).Facts;
    }

    static string ThreeBlocks(string root) {
        File.WriteAllText(Path.Combine(root, ".umpireconfig"), "");
        foreach (var name in new[] { "App", "Lib", "Other" }) {
            Directory.CreateDirectory(Path.Combine(root, name));
            File.WriteAllText(Path.Combine(root, name, ".umpireconfig"), "");
        }
        WriteFacts(root, "App", "Lib.Item, Lib");
        WriteFacts(root, "Lib", null);
        WriteFacts(root, "Other", null);
        return Path.Combine(root, "App");
    }

    static void WriteFacts(string root, string project, string? outsideType) {
        var outside = outsideType is null
            ? ""
            : $"{{\"ref\":\"{outsideType}\",\"local\":false,\"paths\":[],\"tags\":[],\"relations\":[]}},";
        var local = $"{{\"ref\":\"{project}.Own, {project}\",\"local\":true,\"paths\":[\"Own.cs\"],"
            + "\"tags\":[\"kind:class\"],\"relations\":[]}";
        var text = $"{{\"version\":8,\"projectFile\":\"{project}/{project}.csproj\",\"notCompiled\":[],"
            + $"\"filesWithNoType\":[],\"types\":[{outside}{local}],\"id\":{{\"project\":\"{project}\"}}}}";
        var facts = Directory.CreateDirectory(Path.Combine(root, "State", "Facts")).FullName;
        SafeFile.Write(Path.Combine(facts, project + ".facts.json"), text, touches: true);
    }

    static byte[] WithOtherBuildIds(byte[] bytes) {
        using var reader = new PEReader(new MemoryStream(bytes));
        var metadata = reader.GetMetadataReader();
        var mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToByteArray();
        var copy = (byte[])bytes.Clone();
        Guid.NewGuid().ToByteArray().CopyTo(copy, IndexOf(bytes, mvid, reader.PEHeaders.MetadataStartOffset));
        copy[BitConverter.ToInt32(bytes, PeHeaderPointer) + CoffTimeStamp] ^= 0xFF;
        var headers = reader.PEHeaders;
        Assert.That(headers.TryGetDirectoryOffset(headers.PEHeader!.DebugTableDirectory, out var table), Is.True);
        var entries = reader.ReadDebugDirectory();
        Assert.That(entries.Where(entry => entry.DataSize > 0), Is.Not.Empty);
        for (var index = 0; index < entries.Length; index++) {
            copy[table + (index * DebugEntrySize) + DebugEntryTimeStamp] ^= 0xFF;
            for (var at = entries[index].DataPointer; at < entries[index].DataPointer + entries[index].DataSize; at++) {
                copy[at] ^= 0xFF;
            }
        }
        return copy;
    }

    static int LastCodeByteOfAMethod(byte[] bytes) {
        using var reader = new PEReader(new MemoryStream(bytes));
        var metadata = reader.GetMetadataReader();
        var address = metadata.MethodDefinitions
            .Select(method => metadata.GetMethodDefinition(method).RelativeVirtualAddress)
            .First(rva => rva > 0 && reader.GetMethodBody(rva).ExceptionRegions.Length == 0);
        var body = reader.GetMethodBody(address);
        var section = reader.PEHeaders.SectionHeaders.Single(header =>
            address >= header.VirtualAddress && address < header.VirtualAddress + header.VirtualSize);
        return section.PointerToRawData + (address - section.VirtualAddress) + body.Size - 1;
    }

    static int IndexOf(byte[] bytes, byte[] value, int start) {
        for (var at = start; at <= bytes.Length - value.Length; at++) {
            if (bytes.AsSpan(at, value.Length).SequenceEqual(value)) {
                return at;
            }
        }
        throw new InvalidOperationException("The MVID is not in the metadata.");
    }
}
