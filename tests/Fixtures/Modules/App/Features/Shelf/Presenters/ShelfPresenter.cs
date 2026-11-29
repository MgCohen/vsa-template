namespace Shelf.Presenters;

using Umpire.Messages.Contracts;
using Umpire.Vsa.Presenters;

public sealed class ShelfPresenter(IBus bus) : Presenter(bus);
