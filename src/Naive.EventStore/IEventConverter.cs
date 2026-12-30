namespace Naive.EventStore;

public interface IEventConverter<TAggregate>
{
    (string EventType, string Data) Serialize(DomainEvent @event);
    DomainEvent Deserialize(StoredEvent storedEvent);
}
