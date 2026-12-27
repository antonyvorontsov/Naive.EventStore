using System;

namespace Naive.EventStore.Configuration;

internal sealed record StreamMapping<TAggregate, TId>(Func<TId, StreamId> Map);
