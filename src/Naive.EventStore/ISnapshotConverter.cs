namespace Naive.EventStore;

public interface ISnapshotConverter<TAggregate>
{
    string Serialize(TAggregate aggregate);

    /// <summary>Restores aggregate state from a stored snapshot.</summary>
    /// <remarks>Return <see langword="null"/> to replay the stream when the snapshot is unusable.</remarks>
    TAggregate? Deserialize(string data);
}
