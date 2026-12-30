using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Naive.EventStore.IntegrationTests.Domains.Carts.Aggregates;
using Naive.EventStore.IntegrationTests.Domains.Orders.Aggregates;
using Naive.EventStore.IntegrationTests.Infrastructure;
using Naive.EventStore.IntegrationTests.Infrastructure.Enrichers;
using Naive.EventStore.PostgreSQL;
using Shouldly;
using Xunit;

namespace Naive.EventStore.IntegrationTests;

[Collection<DatabaseCollection>]
public sealed class RepositoryTests(Database database)
{
    [Fact(Timeout = TestTimeout.Default)]
    public async Task GetAsync_Order_MinimalRegistration_ReplaysWithoutPendingEvents()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        await using var scope = RepositoryScope.ForOrders(database);
        var repository = scope.GetRepository<Order>();
        var orderId = Guid.NewGuid();
        var order = new Order();
        order.Create(orderId);
        await repository.SaveAsync(order, token);

        // Act
        var restored = await repository.GetAsync(orderId, token);
        var version = restored.Version;
        await repository.SaveAsync(restored, token);

        // Assert
        restored.Id.ShouldBe(orderId);
        version.ShouldBe(new StreamVersion(1));
        restored.Version.ShouldBe(version);
        (await repository.ExistsAsync(orderId, token)).ShouldBeTrue();
    }

    [Fact(Timeout = TestTimeout.Default)]
    public async Task GetAsync_Cart_MissingAggregate_ThrowsWhileFindReturnsNull()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        await using var scope = RepositoryScope.ForCarts(database);
        var repo = scope.GetRepository<Cart>();
        var id = Guid.NewGuid();

        // Act
        var found = await repo.FindAsync(id, token);
        var error = await Record.ExceptionAsync(() => repo.GetAsync(id, token));

        // Assert
        found.ShouldBeNull();
        error.ShouldBeOfType<AggregateNotFoundException>();
    }

    [Fact(Timeout = TestTimeout.Default)]
    public async Task SaveAsync_Cart_UnchangedAfterBatch_EnrichesOnceInRegistrationOrder()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        await using var scope = RepositoryScope.ForCarts(database);
        var repo = scope.GetRepository<Cart>();
        var id = Guid.NewGuid();
        var cart = new Cart();
        cart.Add(id, 1);
        cart.Add(id, 2);

        // Act
        await repo.SaveAsync(cart, token);
        await repo.SaveAsync(cart, token);

        // Assert
        cart.Version.Value.ShouldBe(2);
        var enricher = scope.GetImplementationOfType<FirstEnricher>();
        enricher.Calls.ShouldBe(1);
        var key = new StreamId($"cart-{id}");
        var events = await scope.Get<IEventStore>().ReadAsync(key, token);
        events.Count.ShouldBe(2);
        const string expectedActor = FirstEnricher.ActorName + SecondEnricher.ActorSuffix;
        events.ShouldAllBe(e => e.Metadata[FirstEnricher.ActorKey] == expectedActor);
    }

    [Fact(Timeout = TestTimeout.Default)]
    public async Task GetAsync_Cart_CurrentSnapshot_RestoresWithoutReplay()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        await using var scope = RepositoryScope.ForCarts(database);
        var repo = scope.GetRepository<Cart>();
        var id = Guid.NewGuid();
        var cart = new Cart();
        cart.Add(id, 1);
        cart.Add(id, 2);
        await repo.SaveAsync(cart, token);

        // Act
        var current = await repo.GetAsync(id, token);

        // Assert
        current.Total.ShouldBe(3);
        current.ReplayCount.ShouldBe(0);
        current.Version.ShouldBe(cart.Version);
        var key = new StreamId($"cart-{id}");
        var factory = (RoutingFactory)scope.Get<IEventStoreConnectionFactory>();
        factory.Requests.ShouldAllBe(request => request == key);
    }

    [Fact(Timeout = TestTimeout.Default)]
    public async Task GetAsync_Cart_OlderSnapshot_ReplaysOnlySubsequentEvents()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        await using var scope = RepositoryScope.ForCarts(database);
        var repo = scope.GetRepository<Cart>();
        var id = Guid.NewGuid();
        var cart = new Cart();
        cart.Add(id, 1);
        cart.Add(id, 2);
        await repo.SaveAsync(cart, token);
        cart.Add(id, 4);
        await repo.SaveAsync(cart, token);

        // Act
        var current = await repo.GetAsync(id, token);

        // Assert
        current.Total.ShouldBe(7);
        current.ReplayCount.ShouldBe(1);
        current.Version.ShouldBe(cart.Version);
        var key = new StreamId($"cart-{id}");
        var factory = (RoutingFactory)scope.Get<IEventStoreConnectionFactory>();
        factory.Requests.ShouldAllBe(request => request == key);
    }

    [Fact(Timeout = TestTimeout.Default)]
    public async Task SaveAsync_Cart_StaleAggregate_KeepsVersionAndPendingEvents()
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        await using var scope = RepositoryScope.ForCarts(database);
        var repo = scope.GetRepository<Cart>();
        var id = Guid.NewGuid();
        var cart = new Cart();
        cart.Add(id, 1);
        await repo.SaveAsync(cart, token);
        var stale = await repo.GetAsync(id, token);
        cart.Add(id, 1);
        stale.Add(id, 2);
        await repo.SaveAsync(cart, token);

        // Act
        var first = await Record.ExceptionAsync(() => repo.SaveAsync(stale, token));
        var retry = await Record.ExceptionAsync(() => repo.SaveAsync(stale, token));

        // Assert
        first.ShouldBeOfType<OptimisticConcurrencyException>();
        retry.ShouldBeOfType<OptimisticConcurrencyException>();
        stale.Version.Value.ShouldBe(1);
    }

    [Theory(Timeout = TestTimeout.Default)]
    [InlineData(null, LogLevel.Warning, LogLevel.Warning)]
    [InlineData(LogLevel.Error, LogLevel.Error, LogLevel.Error)]
    [InlineData(LogLevel.None)]
    public async Task SaveAsync_Cart_SnapshotFailure_PreservesCommitAndUsesConfiguredLevel(
        LogLevel? configured,
        params LogLevel[] expected)
    {
        // Arrange
        using var timeout = TestTimeout.Start();
        var token = timeout.Token;
        var levels = new List<LogLevel>();
        await using var scope = RepositoryScope.ForBrokenCartSnapshots(database, levels, configured);
        var repo = scope.GetRepository<Cart>();
        var id = Guid.NewGuid();
        var cart = new Cart();
        cart.Add(id, 42);

        // Act
        await repo.SaveAsync(cart, token);
        await repo.SaveAsync(cart, token);
        await scope.Get<ISnapshotStore>()
            .StoreAsync(new Snapshot(new StreamId(id.ToString()), cart.Version, "{}"), token);
        var restored = await repo.GetAsync(id, token);

        // Assert
        cart.Version.Value.ShouldBe(1);
        restored.Total.ShouldBe(42);
        // Serialization fails on save, then deserialization fails on load. Each failure produces one log entry.
        levels.ShouldBe(expected);
    }
}
