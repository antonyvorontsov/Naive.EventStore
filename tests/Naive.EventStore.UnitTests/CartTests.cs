using System.Linq;
using Naive.EventStore.UnitTests.Domains.Carts.Aggregates;
using Naive.EventStore.UnitTests.Domains.Carts.Events;
using Naive.EventStore.UnitTests.Infrastructure;
using Shouldly;
using Xunit;

namespace Naive.EventStore.UnitTests;

public sealed class CartTests
{
    [Fact]
    public void Delete_ActiveCart_RaisesOnlyCartDeleted()
    {
        // Arrange
        var scenario = AggregateScenario<Cart, int>.Given(new CartCreated(42));

        // Act
        scenario.When(cart => cart.Delete());

        // Assert
        scenario.ThenAggregate(cart => cart.IsDeleted.ShouldBeTrue());
        scenario.ThenEvents(events => events.Single().ShouldBeOfType<CartDeleted>().CartId.ShouldBe(42));
    }

    [Fact]
    public void Delete_AlreadyDeletedCart_RaisesNoEvents()
    {
        // Arrange
        var scenario = AggregateScenario<Cart, int>.Given(new CartCreated(42), new CartDeleted(42));

        // Act
        scenario.When(cart => cart.Delete());

        // Assert
        scenario.ThenEvents(events => events.ShouldBeEmpty());
    }
}
