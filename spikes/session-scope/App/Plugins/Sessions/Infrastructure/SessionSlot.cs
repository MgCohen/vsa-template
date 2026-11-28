namespace SessionNotes.Plugins.Sessions.Infrastructure;

using Microsoft.Extensions.DependencyInjection;

public sealed class SessionSlot : IDisposable {
    Session? session;

    internal bool IsUnit { get; private set; }

    internal void Join(Session parent) {
        if (session is not null) {
            throw new InvalidOperationException("The scope already has a session. Join a unit scope before its first resolve.");
        }
        session = parent;
        IsUnit = true;
    }

    internal Session Resolve(IServiceProvider scope) {
        if (ReferenceEquals(scope, scope.GetRequiredService<SessionHub>().Root)) {
            throw new InvalidOperationException("A session is a scope. Resolve Session in a scope, not in the root provider.");
        }
        return session ??= new Session(scope, scope.GetRequiredService<SessionHub>());
    }

    public void Dispose() {
        if (!IsUnit) {
            session?.Close();
        }
    }
}
