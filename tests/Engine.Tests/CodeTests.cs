using System.Reflection;
using System.Text.RegularExpressions;
using Blocks.Slices.FindBlocks;
using Build.Slices.BuildApp;
using Changes.Slices.FindBlockStamp;
using LoadApp.Slices.LoadApp;
using Operations.Domain.Shared;
using Operations.Infrastructure;
using Tests.Shared;
using Umpire.Engine.Versions;
using Versions.Slices.CheckVersions;
using Model.Slices.CheckBlock;
using Model.Slices.ExportModel;

namespace Engine.Tests;

public sealed class CodeTests {
    static readonly Assembly Engine = typeof(CheckBlockCommand).Assembly;

    static IEnumerable<Type> EngineTypes => Engine.GetTypes().Where(t => !t.IsAbstract && !t.IsInterface);

    [Test]
    public void Each_operation_gives_its_code_group() {
        var operations = EngineTypes.Where(t => typeof(IJobOperation).IsAssignableFrom(t));

        Assert.That(operations, Has.All.Matches<Type>(t => GroupOf(t) is not null));
    }

    [Test]
    public void The_groups_follow_the_order_of_the_operations() {
        Assert.Multiple(() => {
            Assert.That(BuildAppCommand.Group, Is.EqualTo(1));
            Assert.That(FindBlockStampCommand.Group, Is.EqualTo(2));
            Assert.That(FindBlocksCommand.Group, Is.EqualTo(3));
            Assert.That(CheckVersionsCommand.Group, Is.EqualTo(4));
            Assert.That(LoadAppCommand.Group, Is.EqualTo(5));
            Assert.That(ExportModelCommand.Group, Is.EqualTo(7));
            Assert.That(CheckBlockCommand.Group, Is.EqualTo(8));
            Assert.That(OperationCode.Of(CheckBlockCommand.Group, 1), Is.EqualTo(Umpire.CheckModel.DataCodes.NoModel));
        });
    }

    [Test]
    public void Each_operation_has_a_different_group() {
        var groups = EngineTypes.Where(t => typeof(IJobOperation).IsAssignableFrom(t))
            .Select(GroupOf)
            .ToList();

        Assert.That(groups, Is.Unique.And.None.EqualTo(OperationCode.RunGroup));
    }

    [Test]
    public void The_LoadApp_codes_are_in_group_05() {
        Assert.Multiple(() => {
            Assert.That(LoadAppCommand.NoAppAssembly, Is.EqualTo("UMP030501"));
            Assert.That(LoadAppCommand.NoAppClass, Is.EqualTo("UMP030502"));
            Assert.That(LoadAppCommand.ManyAppClasses, Is.EqualTo("UMP030503"));
            Assert.That(LoadAppCommand.NoPackedConstructor, Is.EqualTo("UMP030505"));
            Assert.That(LoadAppCommand.ManyKernels, Is.EqualTo("UMP030506"));
            Assert.That(LoadAppCommand.OtherKernel, Is.EqualTo("UMP030507"));
            Assert.That(LoadAppCommand.ManyDefinitions, Is.EqualTo("UMP030508"));
            Assert.That(LoadAppCommand.NoDefinition, Is.EqualTo("UMP030509"));
            Assert.That(LoadAppCommand.MissingAssembly, Is.EqualTo("UMP030510"));
            Assert.That(LoadAppCommand.IgnoredDefinition, Is.EqualTo("UMP030511"));
            Assert.That(LoadAppCommand.EmptyDefinitionFolder, Is.EqualTo("UMP030512"));
            Assert.That(LoadAppCommand.UnloadedDefinition, Is.EqualTo("UMP030513"));
        });
    }

    [Test]
    public void The_codes_of_each_operation_start_with_the_block_and_the_group_of_the_operation() {
        Assert.Multiple(() => {
            Assert.That(OperationCode.Of(CheckVersionsCommand.Group, 1), Is.EqualTo(VersionCheck.Code));
            Assert.That(FindBlocksCommand.TwoEntries, Is.EqualTo("UMP030301"));
            Assert.That(FindBlocksCommand.BadDefinition, Is.EqualTo("UMP030302"));
            Assert.That(FindBlocksCommand.NoBlock, Is.EqualTo("UMP030303"));
            Assert.That(FindBlocksCommand.CodeWins, Is.EqualTo("UMP030304"));
            Assert.That(FindBlocksCommand.NoUmpirePackage, Is.EqualTo("UMP030305"));
            Assert.That(FindBlocksCommand.NoConfigFile, Is.EqualTo("UMP030306"));
            Assert.That(FindBlocksCommand.NewerRuntime, Is.EqualTo("UMP030307"));
            Assert.That(BuildAppCommand.Failed, Is.EqualTo("UMP030101"));
            Assert.That(FindBlockStampCommand.BlockSame, Is.EqualTo("UMP030202"));
            Assert.That(RunCodes.CouldNotRun, Is.EqualTo("UMP030001"));
            Assert.That(RunCodes.Skipped, Is.EqualTo("UMP030002"));
        });
    }

    [Test]
    public void The_code_list_of_the_SDK_has_each_engine_code_and_no_other() {
        var steps = Engine.GetTypes()
            .Where(t => (t.Name.EndsWith("Codes", StringComparison.Ordinal) && t != typeof(Umpire.CheckModel.RuleCodes))
                || typeof(IJobOperation).IsAssignableFrom(t))
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Where(f => f.FieldType == typeof(string))
            .Select(f => (string)f.GetValue(null)!);
        var rules = typeof(Umpire.CheckModel.RuleCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral).Select(f => (string)f.GetValue(null)!);

        var listed = SdkCodes.All.Where(code => code[3..5] is "02" or "03");

        Assert.That(listed, Is.EquivalentTo(steps.Concat(rules).Concat(HookCodes()).Append(VersionCheck.Code)));
    }

    [Test]
    public void Each_engine_code_is_different() {
        string[] codes = [
            VersionCheck.Code, RunCodes.CouldNotRun, RunCodes.Skipped, BuildAppCommand.Failed, FindBlockStampCommand.BlockSame,
            FindBlocksCommand.TwoEntries, FindBlocksCommand.BadDefinition, FindBlocksCommand.NoBlock,
            FindBlocksCommand.CodeWins, FindBlocksCommand.NoUmpirePackage, FindBlocksCommand.NoConfigFile,
            LoadAppCommand.NoAppAssembly, LoadAppCommand.NoAppClass, LoadAppCommand.ManyAppClasses,
            LoadAppCommand.NoPackedConstructor, LoadAppCommand.ManyKernels,
            LoadAppCommand.OtherKernel, LoadAppCommand.ManyDefinitions, LoadAppCommand.NoDefinition, LoadAppCommand.MissingAssembly, LoadAppCommand.IgnoredDefinition, LoadAppCommand.EmptyDefinitionFolder, LoadAppCommand.UnloadedDefinition,
            FindBlocksCommand.NewerRuntime, FindBlocksCommand.NoDefinitionProject,
        ];

        Assert.That(codes, Is.Unique.And.All.StartsWith(OperationCode.Prefix));
    }

    static IEnumerable<string> HookCodes() {
        var targets = File.ReadAllText(Repo.Path("src", "packages", "Umpire", "build", "Umpire.After.targets"));
        return Regex.Matches(targets, @"Code=""(UMP03\d{4})""").Select(match => match.Groups[1].Value).Distinct();
    }

    static int? GroupOf(Type operation) =>
        operation.GetField("Group", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as int?;
}
