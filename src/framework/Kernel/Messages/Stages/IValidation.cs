namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

public interface IValidation : IBehaviour {
    Error? Validate(Envelope envelope);
}
