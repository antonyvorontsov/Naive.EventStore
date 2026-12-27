namespace Naive.EventStore;

public interface ISnapshotConverter<TAggregate>
{
    string Serialize(TAggregate aggregate);

    /// <summary>Returns null when this snapshot can no longer be used for replay.</summary>
    TAggregate? Deserialize(string data);
}
