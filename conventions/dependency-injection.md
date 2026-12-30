# Dependency injection and ownership

- Expose optional integrations through explicit DI extensions. Put cohesive registrations in one discoverable method and keep `Program.cs` short.
- Choose lifetimes for the whole dependency chain. A singleton must be safe to share. A repository may capture scoped enrichers and snapshot converters. PostgreSQL stores may capture a scoped routing factory.
- Keep caller-supplied data sources under caller ownership. Let DI dispose of the pool it creates from a connection string. Dispose of each open connection with `await using`.
- Validate configuration before returning from registration. Exercise registrations with scope validation enabled.

## ✅ Do

```csharp
services.AddScoped<IEventStoreConnectionFactory, RoutingFactory>();
services.AddScoped<IEventStore, PostgresEventStore>();
```

```csharp
await using var connection = await factory.OpenConnectionAsync(streamId, cancellationToken);
return await connection.QuerySingleAsync<bool>(command);
```

## ❌ Avoid

```csharp
services.AddScoped<IEventStoreConnectionFactory, RoutingFactory>();
services.AddSingleton<IEventStore, PostgresEventStore>();
```

The singleton would capture a factory that can carry request-specific routing information.
