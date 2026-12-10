namespace Operations.Commands;

using Operations.Domain.Shared;
using Umpire.Vsa.Commands;

public abstract record JobOperation<TResult> : ICommand<TResult>, IJobOperation;
