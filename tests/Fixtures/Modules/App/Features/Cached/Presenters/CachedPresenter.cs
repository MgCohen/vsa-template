namespace Cached.Presenters;

using Umpire.Markers;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Presenters;

[AutoRegister(Lifetime.Singleton)]
public sealed class CachedPresenter(IBus bus) : Presenter(bus);
