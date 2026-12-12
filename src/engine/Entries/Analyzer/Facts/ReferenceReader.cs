namespace UmpireEngine;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Umpire.CheckModel;
using TypeKind = Microsoft.CodeAnalysis.TypeKind;

sealed class ReferenceReader {
    readonly SemanticModel model;
    readonly TypeName owner;
    readonly List<TypeName> found = [];

    ReferenceReader(SemanticModel model, TypeName owner) {
        this.model = model;
        this.owner = owner;
    }

    public static IReadOnlyList<FileUse> Read(INamedTypeSymbol type, SourcePlaces places, Func<SyntaxTree, SemanticModel> models) {
        var name = Symbols.NameOf(type);
        var uses = new List<FileUse>();
        foreach (var declaration in type.DeclaringSyntaxReferences.Where(d => places.FileOf(d.SyntaxTree).Length > 0)) {
            var reader = new ReferenceReader(models(declaration.SyntaxTree), name);
            reader.Walk(declaration.GetSyntax());
            var file = places.FileOf(declaration.SyntaxTree);
            uses.AddRange(reader.found.Distinct().Select(target => new FileUse(file, target)));
        }
        return uses;
    }

    static bool IsType(SyntaxNode node) => node is DelegateDeclarationSyntax or BaseTypeDeclarationSyntax { Identifier.ValueText.Length: > 0 };

    void Walk(SyntaxNode root) {
        foreach (var node in root.DescendantNodes(n => n == root || !IsType(n))) {
            if (IsType(node)) {
                continue;
            }
            Visit(node);
        }
    }

    void Visit(SyntaxNode node) {
        switch (node) {
            case SimpleNameSyntax name:
                Name(name);
                break;
            case BaseObjectCreationExpressionSyntax creation when model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor:
                Add(constructor.ContainingType);
                break;
            case ElementAccessExpressionSyntax or ElementBindingExpressionSyntax or BinaryExpressionSyntax
                or PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax or AssignmentExpressionSyntax:
                Used(model.GetSymbolInfo(node).Symbol);
                break;
            case ConstructorInitializerSyntax initializer when model.GetSymbolInfo(initializer).Symbol is IMethodSymbol other:
                Add(other.ContainingType);
                break;
            case SingleVariableDesignationSyntax or ParameterSyntax { Type: null }:
                Inferred(model.GetDeclaredSymbol(node));
                break;
            case InvocationExpressionSyntax when model.GetSymbolInfo(node).Symbol is IMethodSymbol { MethodKind: MethodKind.DelegateInvoke } invoke:
                Add(invoke.ContainingType);
                break;
            case CollectionExpressionSyntax collection:
                AddAll(model.GetTypeInfo(collection).ConvertedType);
                break;
            case InterpolationSyntax interpolation:
                AddAll(model.GetTypeInfo(interpolation.Expression).Type);
                break;
            case ForEachStatementSyntax loop:
                Used(model.GetForEachStatementInfo(loop).GetEnumeratorMethod);
                break;
            case ImplicitArrayCreationExpressionSyntax array:
                AddAll(model.GetTypeInfo(array).Type);
                break;
            case AwaitExpressionSyntax wait:
                Used(model.GetAwaitExpressionInfo(wait).GetAwaiterMethod);
                break;
            case QueryClauseSyntax clause:
                var query = model.GetQueryClauseInfo(clause);
                Used(query.CastInfo.Symbol);
                Used(query.OperationInfo.Symbol);
                break;
            case SelectOrGroupClauseSyntax or OrderingSyntax:
                Used(model.GetSymbolInfo(node).Symbol);
                break;
        }
        if (node is AssignmentExpressionSyntax assignment) {
            Used(model.GetDeconstructionInfo(assignment).Method);
        }
        if (node.Parent is InitializerExpressionSyntax { RawKind: (int)SyntaxKind.CollectionInitializerExpression }) {
            Used(model.GetCollectionInitializerSymbolInfo((ExpressionSyntax)node).Symbol);
        }
        if (node is ExpressionSyntax and not TypeSyntax or IdentifierNameSyntax && model.GetConversion(node) is { IsUserDefined: true } conversion) {
            Used(conversion.MethodSymbol);
        }
    }

    void Name(SimpleNameSyntax name) {
        if (name.Identifier.ValueText == "var" && name.IsVar) {
            AddAll(model.GetTypeInfo(name).Type);
            return;
        }
        var info = model.GetSymbolInfo(name);
        var symbol = info.Symbol ?? (IsInNameOf(name) ? info.CandidateSymbols.FirstOrDefault() : null);
        if (symbol is INamedTypeSymbol type) {
            if (!IsQualifier(name) && !IsCreated(name)) {
                Add(type);
            }
        } else if (name.Parent is AttributeSyntax || name.Parent is QualifiedNameSyntax { Parent: AttributeSyntax }) {
            Add(symbol?.ContainingType);
        } else {
            Used(symbol);
        }
    }

    void Used(ISymbol? symbol) {
        switch (symbol) {
            case IMethodSymbol method when method.MethodKind is not MethodKind.BuiltinOperator and not MethodKind.LocalFunction:
                var owning = (method.ReducedFrom ?? method).ContainingType;
                Add(owning);
                AddArguments(method.TypeArguments.Concat(ArgumentsOf(owning)));
                break;
            case IPropertySymbol or IFieldSymbol or IEventSymbol:
                Add(symbol.ContainingType);
                AddArguments(ArgumentsOf(symbol.ContainingType));
                break;
        }
    }

    void Inferred(ISymbol? symbol) {
        var type = symbol switch {
            ILocalSymbol local => local.Type,
            IParameterSymbol parameter => parameter.Type,
            _ => null,
        };
        AddAll(type);
    }

    void AddArguments(IEnumerable<ITypeSymbol> arguments) {
        foreach (var argument in arguments) {
            AddAll(argument);
        }
    }

    void AddAll(ITypeSymbol? type) {
        foreach (var named in Symbols.Named(type)) {
            Add(named);
        }
    }

    void Add(INamedTypeSymbol? type) {
        if (type is null or { TypeKind: TypeKind.Error } or { IsAnonymousType: true } or { IsTupleType: true }) {
            return;
        }
        var target = Symbols.NameOf(type);
        if (target != owner) {
            found.Add(target);
        }
    }

    static IEnumerable<ITypeSymbol> ArgumentsOf(INamedTypeSymbol? type) => type is null ? [] : Symbols.Arguments(type);

    static bool IsInNameOf(SyntaxNode node) => node.Ancestors().OfType<InvocationExpressionSyntax>()
        .Any(i => i.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" });

    static bool IsCreated(SimpleNameSyntax name) =>
        Outer(name).Parent is ObjectCreationExpressionSyntax creation && creation.Type == Outer(name);

    static SyntaxNode Outer(SimpleNameSyntax name) =>
        name.Parent is QualifiedNameSyntax or AliasQualifiedNameSyntax ? name.Parent : name;

    bool IsQualifier(SimpleNameSyntax name) {
        var right = name.Parent switch {
            QualifiedNameSyntax qualified when qualified.Left == name => qualified.Right,
            QualifiedNameSyntax { Parent: QualifiedNameSyntax outer } qualified when outer.Left == qualified => outer.Right,
            MemberAccessExpressionSyntax access when access.Expression == name => access.Name,
            MemberAccessExpressionSyntax { Parent: MemberAccessExpressionSyntax outer } access when outer.Expression == access => outer.Name,
            _ => null,
        };
        return right is not null && model.GetSymbolInfo(right).Symbol is ITypeSymbol;
    }
}
