namespace Composition.Tests;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Binding;
using Umpire.Kernels;
using Umpire.Vsa.Composition;

[NonParallelizable]
public sealed class AppScopeTests {
    LocalApp<BinderHost> app = null!;

    [SetUp]
    public void StartApp() {
        app = new LocalApp<BinderHost>(new LocalHostTests.PingModule());
        app.Start();
    }

    [TearDown]
    public void StopApp() => app.Stop();

    [Test]
    public async Task A_scoped_service_bound_through_the_binder_is_the_one_that_SendAsync_sees() {
        var view = new NoteView();
        app.Host.Binder!.Bind(view);

        var scope = (await app.Host.SendAsync(new LocalHostTests.ScopeRequest())).Value.Scope;

        Assert.That(view.Note, Is.Not.Null);
        Assert.That(view.Note, Is.SameAs(scope.GetRequiredService<Note>()));
    }

    [Test]
    public async Task The_app_scope_is_the_scope_of_SendAsync() {
        var scope = (await app.Host.SendAsync(new LocalHostTests.ScopeRequest())).Value.Scope;

        Assert.That(app.Host.Scope, Is.SameAs(scope));
    }

    [Test]
    public void The_app_scope_is_null_before_Start_and_after_Stop() {
        var stopped = new LocalApp<BinderHost>(new LocalHostTests.PingModule());
        var running = app.Host;

        app.Stop();

        Assert.That(stopped.Host.Scope, Is.Null);
        Assert.That(running.Scope, Is.Null);
        Assert.That(running.Binder, Is.Null);
    }

    public sealed class Note;

    public sealed class NoteView : IBindable<Note> {
        public Note? Note { get; private set; }

        public void Bind(Note target) => Note = target;
    }

    public sealed class BinderHost : LocalHost {
        public IBinder? Binder { get; private set; }

        public IServiceProvider? Scope => AppScope;

        public override void Dispose() {
            Binder = null;
            base.Dispose();
        }

        protected override void Configure(IServiceCollection services, AppTypes types) {
            base.Configure(services, types);
            services.AddScoped<Note>().AddBinding();
        }

        protected override void Start(IServiceProvider services, AppStop stop) {
            base.Start(services, stop);
            Binder = AppScope!.GetRequiredService<IBinder>();
        }
    }
}
