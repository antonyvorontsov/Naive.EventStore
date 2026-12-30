using Naive.EventStore.IntegrationTests.Domains.Carts.Aggregates;
using Naive.EventStore.IntegrationTests.Domains.Carts.Events;

namespace Naive.EventStore.IntegrationTests.Domains.Carts.Converters;

internal sealed class CartEventConverter : JsonEventConverter<Cart>
{
    public CartEventConverter() => Register<ItemAddedToCart>("added");
}
