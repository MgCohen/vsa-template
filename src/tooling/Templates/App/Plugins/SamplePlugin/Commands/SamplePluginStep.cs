namespace SampleApp.Plugins.SamplePlugin.Commands;

using Umpire.Vsa.Commands;

public abstract record SamplePluginStep<TResult> : ICommand<TResult>;
