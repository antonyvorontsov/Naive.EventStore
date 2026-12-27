using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;

namespace Naive.EventStore;

public static class ServiceCollectionExtensions
{
    /// <summary>Configures storage and validates the application's aggregate registrations.</summary>
    public static IServiceCollection AddEventStore(
        this IServiceCollection services,
        Action<EventStoreBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new EventStoreBuilder(services);
        configure(builder);
        if (!services.Any(s => s.ServiceType == typeof(IEventStore)))
        {
            throw new InvalidOperationException("Configure an event store provider.");
        }

        if (builder.RequiresSnapshots && !services.Any(s => s.ServiceType == typeof(ISnapshotStore)))
        {
            throw new InvalidOperationException("Snapshotting requires an ISnapshotStore.");
        }

        return services;
    }
}
