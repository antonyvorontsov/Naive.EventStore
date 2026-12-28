using System;
using System.Collections.Generic;

namespace Naive.EventStore.UnitTests.Infrastructure;

internal sealed class AggregateScenario<TAggregate, TId>
    where TAggregate : Aggregate<TId>, new()
    where TId : notnull
{
    private readonly TAggregate _aggregate = new();

    private AggregateScenario() { }

    public static AggregateScenario<TAggregate, TId> Given(params DomainEvent[] history)
    {
        var scenario = new AggregateScenario<TAggregate, TId>();
        for (var i = 0; i < history.Length; i++)
        {
            scenario._aggregate.Replay(history[i], new StreamVersion(i + 1));
        }

        return scenario;
    }

    public void When(Action<TAggregate> action) => action(_aggregate);

    public void ThenAggregate(Action<TAggregate> assert) => assert(_aggregate);

    public void ThenEvents(Action<IReadOnlyList<DomainEvent>> assert) => assert(_aggregate.Pending);
}
