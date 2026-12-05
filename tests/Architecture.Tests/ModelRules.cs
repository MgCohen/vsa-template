namespace EngineCore.Tests;

using Facts.Infrastructure;
using StateHelpers;
using Umpire.Architecture;
using Umpire.CheckModel.Export;
using Umpire.Utility;
using Model = Umpire.CheckModel;

public static class ModelRules {
    const string Project = "App";

    public static IReadOnlyList<RuleFinding> Counts(Definition definition, string block, params TypeFacts[] types) =>
        [.. Run(definition, block, types, [], (app, report) => Model.RuleDispatcher.Run(app, app.Types, report))
            .Where(finding => finding.Code == Model.RuleCodes.Count)];

    public static IReadOnlyList<RuleFinding> Matches(Definition definition, string block, params TypeFacts[] types) =>
        Run(definition, block, types, [], (app, report) => {
            foreach (var type in app.Types) {
                if (app.PlacementOf(type) is { IsExternal: false } placement) {
                    Model.MatchCheck.Run(app, type, placement, report);
                }
            }
        });

    public static IReadOnlyList<RuleFinding> BlockPlaces(Definition definition, string block, IReadOnlyList<string> innerBlocks) =>
        Run(definition, block, [], innerBlocks, (app, report) => Model.BlockPlaceCheck.Run(
            app, new BlockFolderSource().Read(new BlockFolderQuery(app.Block, Model.BlockPlaceCheck.Patterns(app))), report));

    static IReadOnlyList<RuleFinding> Run(
        Definition definition, string block, IReadOnlyList<TypeFacts> types, IReadOnlyList<string> innerBlocks,
        Action<Model.Architecture, Model.Report> check) {
        var root = Directory.CreateTempSubdirectory("umpire-rules-").FullName;
        try {
            var actual = Directory.Exists(block) ? block : Directory.CreateDirectory(Path.Combine(root, "block")).FullName;
            using var state = new StateBlock(actual) { Bridge = TypeChains.Of(new ResolvedDefinition(definition)) };
            DefinitionFile.Write(definition, state.Layout.Folder);
            state.Save(Model.ProjectFacts.Of(Project, types.Select(type => FileOf(block, type))));
            var app = state.Load(definition.GetType().FullName!, new Model.StateInput(actual) {
                Mode = Model.CheckMode.Error,
                Projects = [Project],
                InnerBlocks = innerBlocks,
            });
            var report = new Model.Report();
            check(app, report);
            return [.. report.Findings.Select(f =>
                new RuleFinding(f.Code, f.Severity, f.Text, f.File is null ? null : Relative(actual, f.File)))];
        } finally {
            Directory.Delete(root, recursive: true);
        }
    }

    static Model.FileFacts FileOf(string block, TypeFacts type) {
        var file = Relative(block, type.Source!.File);
        var name = new Model.TypeName(type.FullName, type.Assembly);
        var content = new Model.TypeContent(
            Model.TypeKind.Class, Model.MemberAccess.Public, type.IsAbstract, type.IsStatic, type.IsSealed, type.IsRecord,
            false, false, false, [], [], [], [name, .. type.Bases.Select(b => new Model.TypeName(b, ""))],
            [.. type.BaseArguments.Select(a => new Model.TypeName(a, type.Assembly))], [], [], []);
        var references = type.Mentions
            .Select(mention => new Model.ReferenceFact(new Model.TypeName(mention, type.Assembly), Model.ReferenceKind.Create, 1, 1))
            .ToList();
        var location = new Model.TypeLocation(name.Namespace, type.Source.Line, 1);
        return new Model.FileFacts(file, false, [new Model.TypeFacts(name, location, content, references)]);
    }

    static string Relative(string block, string file) => RelativePath.Of(block, file).Replace('\\', '/');

    public sealed record RuleFinding(string Code, Model.Severity Severity, string Text, string? File);
}
