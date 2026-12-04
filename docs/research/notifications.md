# Research: notifications between processes

Status: research, 2026-11-28. No code change.

## The problem

The decision of 2026-11-28: one app has one host in each process. A web app, a CLI call and a local library call are separate apps in separate processes. They share state through a store that permits more than one writer. Hot state (for example a game world that changes each frame, or native handles) lives in one state owner process, and the other apps talk to it.

Today an integration event goes through the in-memory bus (`Pipelines.PublishAsync`, see `docs/handler-pipeline.md`, "Broadcast"). The presenter pipeline delivers the event to each live presenter scope of the same process (`docs/presenter-events.md`). Thus:

```text
CLI process                         web process
  handler ──PublishAsync──▶ bus       bus ──▶ presenters of each circuit
             (in memory)               ▲
                                       └── nothing arrives from the CLI
```

If a CLI app adds a note, an open view of the web app does not show it until a reload.

Terms in this document:

| Term | Meaning |
|---|---|
| Notification | The durable record of one integration event, for other processes. It has a position, an id, a type name, a payload and an origin |
| Notification store | The table or the stream that holds the notifications |
| Writer | The app that publishes the event and appends the notification |
| Reader | An app that reads new notifications and gives them to its local bus |
| Origin | The id of the process instance that wrote the notification. A reader skips its own notifications |

## Prior art

### Summary table

| Approach | Delivery | Order | Latency | Server process | Cost for a small app | Unity | `netstandard2.0` |
|---|---|---|---|---|---|---|---|
| Outbox table + polling relay | At least once | Total order of the outbox position, in one store | The poll interval (100 ms to 1 s) | None more than the store | Low: one table, one loop | Yes, if the store runs in Unity | Yes |
| Change data capture (Debezium and others) | At least once | Order of the database log | Low (ms to s) | Yes: a connector process, often Kafka | High | No | Not applicable (an external process) |
| Postgres `LISTEN`/`NOTIFY` only | At most once (only to connected listeners, not stored) | Commit order | ms | Postgres | Low if Postgres is already there | Weak (Npgsql in Unity is not a common path) | Npgsql has `netstandard2.0` builds (verify the current version) |
| Notification table + `LISTEN`/`NOTIFY` as a wake signal | At least once (the table is the truth, the notify only wakes the reader) | Position order, with a gap risk (see below) | ms | Postgres | Low if Postgres is already there | Weak | As above |
| SQLite table + polling | At least once | Commit order (one writer at a time, so the row id grows in commit order) | The poll interval | None | Lowest | Yes, with a native SQLite for each platform | Yes (`Microsoft.Data.Sqlite`, or `SQLitePCLRaw` directly) |
| SQLite + file watch of the `-wal` file | At least once (the watch only wakes the poll) | As above | Low, but not reliable | None | Low | Platform dependent | `FileSystemWatcher` is in `netstandard2.0`, but its behavior changes with the platform and the file system |
| SQLite update hook (`sqlite3_update_hook`) | Not applicable | | | | | | |
| Event store with subscriptions (EventStoreDB / KurrentDB, Marten) | At least once (persistent subscriptions) or the client keeps its position (catch-up) | Per stream, and global (`$all`) | ms | Yes | Medium to high | Weak (gRPC client) | Mostly modern .NET only (verify) |
| Redis pub/sub | At most once | Per channel | sub-ms | Redis | Medium | Possible, not common | `StackExchange.Redis` has `netstandard2.0` |
| Redis Streams with consumer groups | At least once | Per stream | ms | Redis | Medium | As above | As above |
| NATS core | At most once | Per subject, per publisher | sub-ms | `nats-server` (one small binary) | Medium | Possible | NATS .NET client has a `netstandard2.0` build (verify) |
| NATS JetStream | At least once (exactly once with deduplication and double ack) | Per stream | ms | `nats-server` with JetStream | Medium | As above | As above |
| SignalR backplane (Redis, Azure SignalR) | At most once | Not guaranteed across servers | ms | Redis or the Azure service | Medium | Not applicable | Not applicable |
| MassTransit | At least once (transactional outbox, inbox) | Transport dependent | Transport dependent | A broker, or the SQL transport on Postgres or SQL Server | High (and a commercial license from v9) | No | No (modern .NET) |
| Wolverine | At least once (durable inbox and outbox) | Transport dependent | Transport dependent | Postgres or SQL Server for durability, a broker for transport | High | No | No (modern .NET) |
| NServiceBus | At least once, with an outbox for exactly-once effects | Transport dependent | Transport dependent | A transport (SQL Server, RabbitMQ and others) | High (commercial license) | No | No |
| Orleans (streams, broadcast channels) | Provider dependent | Provider dependent | ms | A silo cluster | High | No | No |

"Verify" marks a fact that this research did not check against the current package.

### Outbox

The writer saves the state and the event in one transaction: the event goes to an outbox table in the same database. A relay reads the outbox and publishes each row. The relay marks a row as sent, or the reader keeps its last position.

- A crash between the save and the publish cannot lose the event, because the event is in the same commit as the state.
- The relay can publish a row two times (after a crash before the mark). So the delivery is at least once, and the reader must accept a duplicate (an inbox table with the ids, or an idempotent handler).
- For Umpire, the reader can read the outbox table directly. Then there is no relay and no broker: the outbox table is the notification store.

### Change data capture

A connector reads the log of the database (the Postgres WAL, the MySQL binlog) and publishes each change. It needs no change in the app. But it publishes rows, not events, and it needs a connector process and normally Kafka. It is too large for Umpire and does not work in Unity.

### Postgres `LISTEN`/`NOTIFY`

`NOTIFY channel, 'payload'` in a transaction goes to each connected session that did `LISTEN channel`, at commit. A session that is not connected gets nothing. The payload is small (below 8000 bytes). So `NOTIFY` alone is at most once.

The common pattern: write the notification to a table, and send `NOTIFY` with no payload or with the position only. The reader wakes on the notify, reads the table after its last position, and also polls at a slow interval in case it missed a notify (for example during a reconnect).

The gap risk: a Postgres sequence gives the position before the commit. Two writers can commit in the other order (position 11 commits before position 10). A reader that has read 11 then skips 10. The fixes: read only below the oldest open transaction (`pg_facts_file_xmin`), or keep a list of missing positions and read them again for some time. SQLite does not have this problem, because only one writer at a time can commit.

### SQLite

SQLite has no notification between processes.

| Mechanism | Works between processes | Detail |
|---|---|---|
| `sqlite3_update_hook`, `sqlite3_commit_hook` | No | Only for changes of the same connection |
| Polling with `SELECT ... WHERE position > @last` | Yes | Simple. The cost is one query for each interval |
| `PRAGMA data_version` | Yes | The value changes when another connection commits to the database. A reader keeps one connection open and reads the pragma at each interval. If the value is the same, it does no query. This makes a short interval cheap |
| File watch of the `-wal` file | Partly | A commit in WAL mode writes to the `-wal` file. A file watch can wake the poll. It is not reliable on network drives, in some containers and on some mobile platforms. Use it only to wake the poll, never as the truth |
| WAL mode with more than one writer | Yes | WAL lets readers read while one writer writes. Writers take turns. Set `busy_timeout`, so a writer waits for the lock and does not fail at once |

SQLite runs in Unity, but it needs a native library for each platform (the `e_sqlite3` bundle of `SQLitePCLRaw`, or a Unity SQLite package). With IL2CPP, test the native binding on each target platform.

### Event store with subscriptions

An event store (EventStoreDB, now KurrentDB, or Marten on Postgres) keeps each event in a stream, with a global position. A catch-up subscription reads from a position and then waits for new events. A persistent subscription keeps the position on the server and gives each event at least once.

This is the most natural model: the notification store is an event store with one stream. But a dedicated event store server is too large for a small app, and its client does not fit Unity well. The Umpire notification store can copy the model (a global position, read after a position, then wait) on a plain table.

### Pub/sub brokers

Redis pub/sub and NATS core are fast and simple, but at most once: a reader that is not connected loses the message. Redis Streams and NATS JetStream keep the messages and give at least once. Each one needs a server process. NATS is one small binary, so it is the best broker for a later daemon setup, but it is still one more process to install and start.

### SignalR backplane

A SignalR backplane connects many web servers of one app, so that a message to a group reaches the clients on each server. It is at most once and it is not durable. It solves "many web servers", not "a CLI process tells a web process". A CLI could call a hub of the web app as a SignalR client, but then the CLI needs the web app to run, and the event is lost when it does not run.

### Frameworks

| Framework | What it does | What Umpire can take |
|---|---|---|
| MassTransit | Transports, a bus outbox (EF Core, MongoDB), a consumer inbox, a SQL transport on Postgres and SQL Server | The pair outbox (writer) and inbox (reader deduplication). The transport abstraction is too large |
| Wolverine | Durable inbox and outbox in Postgres or SQL Server, durable local queues, a polling agent | A local queue that is durable in the same database as the state |
| NServiceBus | The outbox gives exactly-once effects: the handler result and the outgoing messages commit in one transaction, with deduplication by message id | The rule: deduplicate by the message id at the reader |
| Orleans | Virtual actors (grains), streams and broadcast channels inside a cluster of silos | The state owner model: one owner of hot state, and other processes call it. Not the runtime |

None of these frameworks runs in Unity or targets `netstandard2.0`, and three of them need a broker or a database server. Umpire can take their patterns, not their packages.

## Recommended design

Keep integration events in memory. Add an optional cross-process transport with two parts: a writer step that appends a notification, and a reader that gives new notifications to the local presenter pipeline. The notification store is a port. The first adapter is SQLite with polling.

```text
CLI process (writer)                         notification store            web process (reader)
                                             (SQLite file, WAL)
handler ─PublishAsync─▶ event pipeline                                     NotificationFeed (a loop of the host)
                         ├─ local handlers                                  every 250 ms:
                         └─ after step: NotifyStep ──append──▶  position     data_version changed?
                              (only events of a                 id           └─ read rows after the last position
                               notified type)                   type            skip own origin
                                                                payload         decode
                                                                origin          ─▶ Pipelines: presenter pipeline only
                                                                                   ─▶ each live presenter scope
                                                                                   ─▶ Changed ─▶ view renders
```

### Parts

| Part | Place | Job |
|---|---|---|
| `INotified` (or a base `NotifiedEvent`) | `Umpire.Vsa.Contracts.Events` | Marks an integration event type that crosses processes. The rule is by type: a pipeline step selects the events by their type, as each other step |
| `INotificationStore` | A new component, for example `src/framework/Components/Notifications/` (Umpire.Notifications, `netstandard2.0`) | The port: `Append(notifications)`, `ReadAfter(position, max)`, `Changed()` (a cheap check, for example `data_version`), `Trim(before)` |
| `INotificationCodec` | The same component | Gives a type name and a payload for an event, and the reverse. The default in .NET can use `System.Text.Json`. A Unity package gives its own codec |
| `NotifyStep` | `Umpire.Vsa.Handlers.Events` (a step of the event pipeline) | An after step of the event pipeline. If the event is `INotified` and the publish is accepted, it appends one notification |
| `NotificationFeed` | The component, with VSA glue | Reads new notifications, skips its own origin, decodes each one and sends it to the presenter pipeline only |
| The loop | Each host that has views | `WebHost`: a background service. Unity: the shell calls the feed from its main loop, for example one time each second or each N frames. A console host has no loop: a CLI call only writes |
| `SqliteNotificationStore` | An adapter package, not the core | The first adapter. One table, WAL mode, `busy_timeout` |

The framework rules stay true:

| Rule | How the design keeps it |
|---|---|
| No host knows VSA | A host only runs a loop that calls a host-neutral `INotificationFeed.PollAsync`. The VSA part (the presenter pipeline) is behind it |
| The pipeline is by type | `NotifyStep` selects `INotified` events by type. The feed sends to the presenter pipeline, which takes `Presenter` handlers by type |
| `netstandard2.0` for portable code | The port, the step, the feed and the codec interface are `netstandard2.0`. The SQLite adapter and a `System.Text.Json` codec are separate packages |
| Modules talk with commands and events | No change. A notification is a copy of an event for views, not a new kind of message |

### Why "presenters only"

If the reader gives a notification to the event pipeline, the module handlers of the web app run again for an event that the handlers of the CLI app already ran. A handler that writes state then writes it two times. The views only need to refresh. So the reader sends a notification to the presenter pipeline only. A module that needs a cross-process reaction on its state uses a command to the state owner, not a notification.

### Delivery rules

| Rule | Detail |
|---|---|
| At least once | A reader can get a notification two times (after a crash before it saves its position). The presenter rule already asks for this: "Make `HandleAsync` safe for a change that the presenter has already applied" |
| Order | The order of the positions. In SQLite, this is the commit order |
| Own events | The writer process also reads its own notifications. The reader skips the rows of its own origin, because the local bus already delivered them |
| Start position | A reader starts at the end of the store. The views load their state with a request at start, so the old notifications have no use |
| Retention | The writer or the reader deletes the notifications that are older than a time limit (for example one hour) |
| Same commit as the state | If the state store and the notification store are the same SQLite file, the adapter can write both in one transaction (a real outbox). If they are different stores, the step writes after the save, and a crash between the two loses the notification. Version 1 accepts this, because a lost notification only makes a view old until its next reload |

### Version 1

1. The marker `INotified` and `NotifyStep` in the event pipeline.
2. The port `INotificationStore`, the codec interface, `NotificationFeed` and `AddNotifications(...)`.
3. A SQLite adapter: one table `umpire_notifications(position INTEGER PRIMARY KEY AUTOINCREMENT, id TEXT, type TEXT, payload TEXT, origin TEXT, created INTEGER)`, WAL mode, a poll interval of 250 ms with `PRAGMA data_version`.
4. The loop in `WebHost` (a background service). The interval is a module setting in `.umpireconfig`.
5. A test with two apps in two processes: the CLI app publishes, and a presenter of the web app gets the event in less than one second.

Expected latency: the poll interval plus some ms. Expected cost when idle: one `PRAGMA data_version` call each 250 ms.

### What a daemon adds later

A daemon (the state owner, or a small notification process) adds:

| Gain | Detail |
|---|---|
| Push in place of poll | The readers keep a connection (a named pipe, a Unix socket or a WebSocket) and get each notification at once |
| Hot state | The game world and native handles live there. Other apps send commands to it |
| A fast CLI | A CLI call becomes a thin client of a composed process (see `start-cost.md`: about 20 to 30 ms in place of about 150 ms) |
| One writer | The daemon writes all state, so there is no write lock between processes |

The port stays the same: a daemon adapter of `INotificationStore` pushes in place of the poll, and the step and the feed do not change. Postgres with `LISTEN`/`NOTIFY` is another adapter of the same port for a server app.

## Open questions

| Question | Options | Opinion |
|---|---|---|
| Which pipelines get a notification? | A: presenters only. B: each event pipeline, as a local event. C: a choice for each event type | A. B runs the handlers two times. C can come later as a second marker |
| Which events cross? | A: each integration event. B: the events of a marked type (`INotified`). C: a list in `.umpireconfig` | B. It is by type, the definition can check it, and the cost is visible in the code |
| Where is the code? | A: a new framework component `Umpire.Notifications` with VSA glue in the pack. B: all in the VSA pack. C: an outside package | A for the port and the feed, and an adapter package for SQLite. The SQLite native library must not be in `Umpire.dll` |
| The codec | A: `System.Text.Json` only. B: a port with a default | B. Unity often uses another serializer, and `System.Text.Json` in Unity needs care |
| One commit with the state | A: always (the store must be the state store). B: when the adapter can (same SQLite file), else after the save | B for version 1. A forces one store for all modules |
| Must a CLI call wait for the readers? | A: no, it only appends. B: it waits for an ack | A. The CLI ends at once. A reader that is not running reads nothing, and that is correct for views |
| Multi-user web app | A: each presenter filters, as now. B: a user id in the notification | A for now. It is the current presenter rule. B is a later field of the notification |
| Should a state owner replace the store for hot state? | A: yes, the state owner is the writer of hot state and pushes its own notifications. B: the state owner also writes to the store | A. A game world that changes each frame must not write each change to a table. The state owner pushes a summary at a lower rate |
| A notification table in Postgres for server apps | A: polling only. B: `LISTEN`/`NOTIFY` as a wake signal, with the gap fix | B, as a second adapter, after version 1 |
