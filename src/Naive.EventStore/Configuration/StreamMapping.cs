using System;

namespace Naive.EventStore;

internal sealed record StreamMapping<TAggregate, TId>(Func<TId, StreamId> Map);
