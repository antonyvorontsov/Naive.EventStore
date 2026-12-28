using Naive.EventStore.UnitTests.Domains.Carts.Aggregates;
using Naive.EventStore.UnitTests.Domains.Carts.Events;

namespace Naive.EventStore.UnitTests.Domains.Carts.Converters;

internal sealed class CartConverter : JsonEventConverter<Cart>
{
    public CartConverter() => Register<CartCreated>("created", "cart-created-v1");
}
