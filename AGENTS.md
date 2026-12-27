# Naive.EventStore

This guide applies to the whole solution. Write code, comments, exceptions, tests and documentation in English.

## Where to make changes

- Keep the aggregate model, repositories, storage contracts, event conversion, metadata enrichment, snapshot policy and configuration in `src/Naive.EventStore`. Applications can use the event store directly without registering aggregates.
- Implement event and snapshot storage with Dapper and Npgsql in `src/Naive.EventStore.PostgreSQL`. Keep schema SQL in `src/Naive.EventStore.PostgreSQL.Migrations` so applications can schedule migrations independently.
- Keep optional integrations outside the core. Expose them through explicit DI extension methods and decorators. Allow applications to replace the connection factory, event store and snapshot store independently.
- Keep the root README concise and focused on library users. Explain what the library does, show a minimal usage example and link to longer examples. Keep contributor instructions for local builds, tests, formatting and packaging in AGENTS.md and the Makefile.
- When registration or setup changes, keep the short [README](README.md) example and its [integration test](tests/Naive.EventStore.IntegrationTests/RepositoryTests.cs) and its [registration](tests/Naive.EventStore.IntegrationTests/Infrastructure/RepositoryScope.cs) in sync.

## Aggregate lifecycle and repository behavior

An **aggregate** enforces business rules as a unit. Its **stream** is the ordered history of events that describe changes to that aggregate. Use these terms consistently in public APIs, tests and documentation.

- Let applications keep their domain identifier types. Require an explicit `UseStreamId` mapping per aggregate. Keep it stable across CLR renames and distinct across aggregates that share a local ID, such as `order-42` and `customer-42`.
- For a new domain event, `Apply` calls `When` to update state and records the event as pending. Keep pending events until the append succeeds. The aggregate's `Version` reflects only committed events. Skip storage when saving an unchanged aggregate.
- For full replay, create an empty aggregate through its public parameterless constructor. The first event establishes initial state. Call `When` directly in event number order so replay never creates pending events. Leave event dispatch inside `When` to the application.
- For a missing aggregate, `FindAsync` returns null and `GetAsync` throws `AggregateNotFoundException`. Both methods load the current state.

## Event representation and metadata

- Map event types to stable, explicit names per aggregate. Write the current name and retain earlier names as read aliases when renaming. Use `AddEvent<TEvent>` for small catalogs and consider a dedicated converter for large ones.
- Preserve the instant the event occurred, even when persistence happens later. The application sets `DomainEvent.OccurredAt`. The default converter omits it from JSON and restores it from the stored occurrence time during replay.
- Keep the default property naming of `System.Text.Json` unless the application supplies `JsonSerializerOptions` or replaces the converter.
- Store metadata such as actor identity alongside events. Register enrichers explicitly with `AddMetadataEnricher<T>` (scoped by default). For each nonempty save, invoke each enricher once in registration order on the same dictionary. Use `metadata[key] = value` so later assignments win. Share the resulting metadata across the batch.

## Stream reads and appends

The **stream version** is the last committed event number, or zero for an empty stream. The **expected version** is the version the writer assumes when appending. Use `StreamId` for stream identifiers and `StreamVersion` for versions, event numbers and read bounds. Keep conversions explicit.

- Accept a nonempty, ordered batch of `EventData`. Create a stream only at expected version zero. Assign consecutive event numbers starting at one and return the committed stream version. A version mismatch rejects the entire batch.
- Keep transaction control in PostgreSQL `AppendAsync`. On one connection and transaction, insert the stream or conditionally advance its version, then insert the batch with `unnest`. Treat a stream write returning no row as a concurrency conflict. Roll back the version change if any event insert fails.
- Read in event number order with inclusive bounds. Buffer the results and release the connection before returning an `IReadOnlyList<StoredEvent>`. Return an empty list for a missing stream.

## PostgreSQL routing and schema

- Pass the stream ID to `OpenConnectionAsync` for custom routing. The default factory uses one data source. The library owns a data source it creates from a connection string. The application retains ownership of a supplied data source. The caller disposes the open connection returned by the factory.
- Keep stream creation time internal to storage. Provision monthly partitions with UTC boundaries. Use the original `stream_created_at` returned by the stream write for every event, including appends in later months.
- Preserve the event primary key `(id, stream_created_at)` and uniqueness of `(stream_id, number, stream_created_at)`. Keep stream versions nonnegative and event numbers and snapshot versions positive. The schema uses no foreign keys.
- Treat the `bigserial` event row ID as local to one database. Shards can reuse IDs and transactions can commit out of ID order. Never use row IDs for replay order or as proof that a checkpoint covers all earlier commits.

## Snapshot recovery

A **snapshot** caches aggregate state at a committed stream version. Event history remains authoritative.

- Enable snapshots per aggregate with a converter and a positive event interval. Take a snapshot when the number of events since the previous snapshot reaches or exceeds the interval. Prevent delayed writes from replacing newer snapshots.
- Restore a valid snapshot and replay subsequent events through the end of the stream. Fall back to full replay when no usable snapshot exists. A missing snapshot or a converter returning null needs no error log.
- Once events commit, a snapshot failure must leave the save successful. Reporting failure could cause a caller to retry a committed change. Log snapshot errors at the aggregate's configured level (default `LogLevel.Warning`). Severity affects diagnostics only.

## Implementation conventions

- Use explicit per-file `using` directives and file-scoped namespaces. Keep shared build settings in `Directory.Build.props` and package versions in `Directory.Packages.props`.
- Give each top-level class, record and interface a file named after the type. Related generic and non-generic variants may share a file. Keep private nested types with their owner. Examples may group closely related types.
- Always use braces for control flow. Keep short calls and signatures on one line. When wrapping at 120 columns, break after the opening parenthesis and put each argument or parameter on its own indented line.
- Give each Dapper query a dedicated parameter class that maps domain inputs to database values. Use `@{nameof(ExistsParameters.StreamId)}` for placeholders and `AS {nameof(EventRow.EventType)}` for result aliases in interpolated SQL. Pass values through Dapper parameters.
- Require and propagate an explicit `CancellationToken` for async APIs.
- Validate configuration during registration. Focus XML documentation on client-facing methods and extension points.
- Place tests first in each test class, followed by helpers and lifecycle methods. Keep test domains and infrastructure in separate directories. Split scenarios that require conditional logic into separate tests or use data-driven expectations.
- Name tests `{MethodName}_{Scenario}_{ExpectedResult}`. Separate multiple scenario conditions with underscores. For repository integration tests, include the domain first in the scenario, as in `{MethodName}_{DomainName}_{StateUnderTest}_{ExpectedResult}`. In every test, mark the three phases with separate `// Arrange`, `// Act` and `// Assert` comments.
- Use xUnit v3 and Shouldly. Cover configuration and conversion in unit tests. Exercise SQL, transaction rollback, concurrent writers and partition routing against real PostgreSQL in integration tests.

## Formatting and verification

Run GNU Make from the repository root with the .NET 10 and 11 SDKs installed. Use `make help` to list targets.

- Use `make format` to apply .NET fixes and `make format-check` to check without editing files. Keep automated style rules in [.editorconfig](.editorconfig). Review the 120-column wrapping rules manually when using `dotnet format`, which does not apply ReSharper settings.
- Use `make build` for a Release build and `make test-unit` for a fast check without Docker.
- For code changes, run `make test` to reproduce [CI](.github/workflows/ci.yml) on both target frameworks. Use `make test-integration` to run only the PostgreSQL tests.
- Start a Docker-compatible runtime before running integration tests. Testcontainers provisions PostgreSQL 18 and applies the schema. The [Makefile](Makefile) detects the default Colima socket when `DOCKER_HOST` is unset.
- For packaging changes, also run `make pack`. Report any checks that could not run.
