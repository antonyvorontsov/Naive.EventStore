# Integration test isolation

Share the PostgreSQL 18 Testcontainers fixture through the xUnit collection. Create a fresh stream ID and service scope for each case. Each test owns and disposes its resources. Keep SQL in private helpers or a fixture and pass cancellation through Dapper commands.

The one-second limit applies to each test case. Fixture startup happens separately. `TestTimeout.Start()` creates a fresh source linked to xUnit cancellation. Use the same limit on the xUnit attribute to cover code that ignores the token.

## ✅ Do

```csharp
[Fact(Timeout = TestTimeout.Milliseconds)]
public async Task GetAsync_Cart_MissingAggregate_ThrowsNotFound()
{
    // Arrange
    using var timeout = TestTimeout.Start();
    await using var scope = RepositoryScope.ForCarts(database);
    var repo = scope.GetRepository<Cart>();
    var id = Guid.NewGuid();

    // Act
    var error = await Record.ExceptionAsync(() => repo.GetAsync(id, timeout.Token));

    // Assert
    error.ShouldBeOfType<AggregateNotFoundException>();
}
```

## ❌ Avoid

```csharp
private static readonly Guid SharedId = Guid.NewGuid();

[Fact]
public async Task ReadCart()
{
    var repo = sharedProvider.GetRequiredService<IAggregateRepository<Cart, Guid>>();
    var cart = await repo.GetAsync(SharedId, CancellationToken.None);
    cart.Total.ShouldBe(10);
}
```

The second test depends on another test having created a specific cart and has no cancellation deadline.
