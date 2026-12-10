namespace Facts.Infrastructure;

using System.Reflection.Metadata;
using TypeName = Facts.Domain.Shared.TypeName;

sealed class BodyUses(SymbolReader symbols, MetadataNames names) {
    MetadataReader Metadata => symbols.Metadata;

    public IEnumerable<BodyUse> Of(MethodDefinitionHandle method) {
        if (symbols.BodyOf(method) is not { } body) {
            return [];
        }
        var found = new List<BodyUse>();
        foreach (var token in IlCode.Tokens(body)) {
            found.AddRange(Used(token));
        }
        if (!body.LocalSignature.IsNil) {
            var locals = Metadata.GetStandaloneSignature(body.LocalSignature).DecodeLocalSignature(names.Signatures, null);
            found.AddRange(locals.SelectMany(local => local).Select(name => new BodyUse(name, 0)));
        }
        foreach (var region in body.ExceptionRegions.Where(r => !r.CatchType.IsNil)) {
            found.AddRange(names.Of(region.CatchType).Select(name => new BodyUse(name, region.HandlerOffset)));
        }
        return found;
    }

    IEnumerable<BodyUse> Used(IlToken token) {
        var handle = token.Handle;
        switch (handle.Kind) {
            case HandleKind.TypeDefinition or HandleKind.TypeReference or HandleKind.TypeSpecification:
                return Named(names.Of(handle), token.Offset);
            case HandleKind.MethodDefinition:
                var method = Metadata.GetMethodDefinition((MethodDefinitionHandle)handle);
                return Named([names.Of(method.GetDeclaringType())], token.Offset);
            case HandleKind.FieldDefinition:
                var field = Metadata.GetFieldDefinition((FieldDefinitionHandle)handle);
                return Named([names.Of(field.GetDeclaringType())], token.Offset);
            case HandleKind.MemberReference:
                return OfReference((MemberReferenceHandle)handle, token);
            case HandleKind.MethodSpecification:
                var specification = Metadata.GetMethodSpecification((MethodSpecificationHandle)handle);
                var arguments = specification.DecodeSignature(names.Signatures, null).SelectMany(a => a)
                    .Select(name => new BodyUse(name, token.Offset));
                return Used(token with { Handle = specification.Method }).Concat(arguments);
            default:
                return [];
        }
    }

    IEnumerable<BodyUse> OfReference(MemberReferenceHandle handle, IlToken token) {
        var reference = Metadata.GetMemberReference(handle);
        var parent = reference.Parent.Kind == HandleKind.MethodDefinition
            ? [names.Of(Metadata.GetMethodDefinition((MethodDefinitionHandle)reference.Parent).GetDeclaringType())]
            : names.Of(reference.Parent);
        return Named(parent, token.Offset);
    }

    static IEnumerable<BodyUse> Named(IReadOnlyList<TypeName> found, int offset) => found.Select(name => new BodyUse(name, offset));
}
