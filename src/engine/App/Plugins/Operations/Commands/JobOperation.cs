namespace Operations.Commands;

using Operations.Domain.Shared;
using Umpire.Messages.Contracts;

public abstract record JobOperation<TResult> : ICommand<TResult>, IJobOperation;
