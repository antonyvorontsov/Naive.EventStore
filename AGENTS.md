# Naive.EventStore

This guide applies to the whole solution. Write code, comments, exceptions, tests and documentation in English.

## Where to make changes

- Keep the aggregate model, repositories, storage contracts, event conversion, metadata enrichment, snapshot policy and configuration in `src/Naive.EventStore`. Applications can use the event store directly without registering aggregates.
- Implement event and snapshot storage with Dapper and Npgsql in `src/Naive.EventStore.PostgreSQL`. Keep schema SQL in `src/Naive.EventStore.PostgreSQL.Migrations` so applications can schedule migrations independently.
- Keep optional integrations outside the core. Expose them through explicit DI extension methods and decorators. Allow applications to replace the connection factory, event store and snapshot store independently.
- Keep the root README concise and focused on library users. Explain what the library does, show a minimal usage example and link to longer examples. Keep contributor instructions for local builds, tests, formatting and packaging in AGENTS.md and the Makefile.
- When registration or setup changes, keep the short [README](README.md) example, [integration test](tests/Naive.EventStore.IntegrationTests/RepositoryTests.cs) and [registration](tests/Naive.EventStore.IntegrationTests/Infrastructure/RepositoryScope.cs) in sync.

## Conventions

Read the relevant guides before changing code. Each guide pairs a recommended example with a counterexample. Keep its examples in sync when changing a contract.

| Change | Guides |
| --- | --- |
| C# structure and style | [Files and namespaces](conventions/organisation.md), [naming](conventions/naming.md), [formatting](conventions/formatting.md), [methods](conventions/methods.md) |
| Public contracts | [Domain primitives](conventions/primitives.md), [validation](conventions/validation.md), [cancellation](conventions/cancellation.md) |
| Application code | [Application boundaries](conventions/application.md), [HTTP models](conventions/api.md), [errors and retries](conventions/errors-and-retries.md) |
| Registration and ownership | [Dependency injection](conventions/dependency-injection.md) |
| Repository behavior | [Aggregates and replay](conventions/aggregates.md), [event representation and metadata](conventions/events.md), [snapshot recovery](conventions/snapshots.md) |
| Persistence | [Stream reads and appends](conventions/streams.md), [Dapper](conventions/dapper.md), [PostgreSQL routing and schema](conventions/partitions.md) |
| Tests | [Test design and naming](conventions/testing.md), [integration test isolation](conventions/integration-tests.md) |
| Documentation | [XML and comments](conventions/documentation.md), [READMEs and examples](conventions/readme.md) |
| Automation | [Formatting, linting and CI](conventions/tooling.md) |

Preserve four invariants across layers. Replay creates no pending events. Enrichers run once per batch in registration order. A stream version and its events commit together. Snapshot failure after commit leaves the save successful.

## Formatting and verification

Run GNU Make from the repository root with the .NET 10 and 11 SDKs installed. Use `make help` to list targets.

- Use `make format` to apply fixes. Run `make lint` for a strict local format check and Release build.
- In [CI](.github/workflows/ci.yml), run `make format-check` in the `format` job and require it with `needs: format` in the `test` job. Formatting, build and test failures must all fail CI. Treat build warnings as errors locally and in CI.
- Use `make build` for a Release build and `make test-unit` for a fast check without Docker.
- For code changes, run `make test` on both target frameworks. Use `make test-integration` to run only the PostgreSQL tests.
- Start a Docker-compatible runtime before running integration tests. Testcontainers provisions PostgreSQL 18 and applies the schema. The [Makefile](Makefile) detects the default Colima socket when `DOCKER_HOST` is unset.
- For packaging changes, also run `make pack`. Report any checks that could not run.
