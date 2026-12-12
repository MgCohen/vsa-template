namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

sealed record ChainRun(Chain Chain, Envelope?[] Envelopes, Type Message);
