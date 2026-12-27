using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;

namespace Naive.EventStore;

public sealed class EventStoreBuilder
{
    internal EventStoreBuilder(IServiceCollection services) => Services = services;

    /// <summary>Exposes registrations to provider and module extension methods.</summary>
    public IServiceCollection Services { get; }
    internal bool RequiresSnapshots { get; set; }

    /// <summary>Runs enrichers in registration order for each batch of pending events.</summary>
    public EventStoreBuilder AddMetadataEnricher<TEnricher>(ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where TEnricher : class, IMetadataEnricher
    {
        if (!Enum.IsDefined(lifetime))
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        }

        Services.Add(new ServiceDescriptor(typeof(IMetadataEnricher), typeof(TEnricher), lifetime));
        return this;
    }

    /// <summary>Registers a scoped repository, a stream ID mapping and event conversion for this aggregate.</summary>
    public EventStoreBuilder AddAggregate<TAggregate, TId>(Action<AggregateBuilder<TAggregate, TId>> configure)
        where TAggregate : Aggregate<TId>, new()
        where TId : notnull
    {
        ArgumentNullException.ThrowIfNull(configure);
        if (Services.Any(s => s.ServiceType == typeof(IAggregateRepository<TAggregate, TId>)))
        {
            throw new InvalidOperationException($"Aggregate '{typeof(TAggregate)}' is already registered.");
        }

        var aggregate = new AggregateBuilder<TAggregate, TId>();
        configure(aggregate);
        aggregate.Register(this);
        return this;
    }
}
