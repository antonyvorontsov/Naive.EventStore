# READMEs and examples

The [root README](../README.md) is a short introduction for library users. Show the purpose, minimum setup, a working usage example and links to examples. Keep local test, formatting, build and packaging commands in the [Makefile](../Makefile) and [agent guide](../AGENTS.md).

Omit `using` directives from README snippets. Keep the registration snippet synchronized with [the tested setup](../tests/Naive.EventStore.IntegrationTests/Infrastructure/RepositoryScope.cs). In an example README, introduce the domain first, then show focused highlights, a source map and run instructions. Keep demonstrations small. Include an alternative implementation only when it teaches a useful choice.

## ✅ Do

Show a user how to persist and load an order.

```csharp
var order = new Order();
order.Create(orderId);
await repository.SaveAsync(order, cancellationToken);
var restored = await repository.GetAsync(orderId, cancellationToken);
```

## ❌ Avoid

Filling the root quick start with contributor setup obscures the library API.

```sh
colima start
make restore
make format-check
make test-integration
make pack
```
