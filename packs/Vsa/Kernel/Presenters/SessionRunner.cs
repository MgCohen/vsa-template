namespace Umpire.Vsa.Presenters;

using Microsoft.Extensions.Logging;
using Umpire.Messages.Contracts;
using Umpire.Messages.Handlers;

public sealed class SessionRunner(Sessions sessions, ILogger<SessionRunner> logger) : IRunner {
    public async Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
        Task? own = null;
        foreach (var session in sessions.Now()) {
            var isOrigin = ReferenceEquals(session.Services, envelope.Services);
            var waits = isOrigin && !session.IsBusy;
            var delivery = isOrigin ? envelope : envelope.InScope(session.Services);
            var queued = session.EnqueueAsync(() => RunInAsync(session, delivery, run));
            sessions.Track(queued);
            if (waits) {
                own = queued;
            }
        }
        if (own is not null) {
            await own.ConfigureAwait(false);
        }
    }

    async Task RunInAsync(Session session, Envelope envelope, Func<Envelope, Task> run) {
        if (!session.IsOpen) {
            return;
        }
        try {
            await run(envelope);
        } catch (OperationCanceledException) when (envelope.Cancellation.IsCancellationRequested) {
            return;
        } catch (Exception e) when (session.IsOpen) {
            logger.LogError(e, "The presenters failed on {Event}.", envelope.Message.GetType().Name);
            return;
        } catch (Exception) {
            return;
        }
        if (!session.IsOpen) {
            return;
        }
        foreach (var exception in envelope.HandlerExceptions) {
            logger.LogError(exception, "A presenter failed on {Event}.", envelope.Message.GetType().Name);
        }
        if (envelope.HandlerExceptions.Count == 0 && envelope.Error is { } error) {
            logger.LogError(
                "The presenters failed on {Event}: {Error}", envelope.Message.GetType().Name, error.Message);
        }
    }
}
