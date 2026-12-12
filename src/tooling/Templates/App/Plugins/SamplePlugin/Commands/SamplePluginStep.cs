namespace SampleApp.Plugins.SamplePlugin.Commands;

using Umpire.Messages.Contracts;

public abstract record SamplePluginStep<TResult> : ICommand<TResult>;
