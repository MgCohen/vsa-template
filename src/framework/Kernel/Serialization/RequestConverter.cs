namespace Umpire.Serialization;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

sealed class RequestConverter(HandledMessages handled) : Converter<IRequest> {
    protected override IEnumerable<Type> Candidates(SerializerContext context) =>
        base.Candidates(context).Where(handled.Contains);
}
