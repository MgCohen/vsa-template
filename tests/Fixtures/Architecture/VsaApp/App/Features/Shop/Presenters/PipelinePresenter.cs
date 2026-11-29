namespace VsaApp.Features.Shop.Presenters;

using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;
using Umpire.Vsa.Presenters;

sealed class PipelinePresenter(IBus bus, Pipelines pipelines) : Presenter(bus) {
    public bool IsSame(Pipelines other) => ReferenceEquals(other, pipelines);
}
