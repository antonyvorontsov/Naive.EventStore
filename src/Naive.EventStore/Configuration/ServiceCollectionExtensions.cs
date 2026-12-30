using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;

namespace Naive.EventStore.Configuration;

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
        EnsureEventStoreIsRegistered(services);
        if (builder.RequiresSnapshots)
        {
            EnsureSnapshotStoreIsRegistered(services);
        }

        return services;
    }

    private static void EnsureEventStoreIsRegistered(IServiceCollection services)
    {
        if (!services.Any(s => s.ServiceType == typeof(IEventStore)))
        {
            throw new InvalidOperationException("Configure an event store provider.");
        }
    }

    private static void EnsureSnapshotStoreIsRegistered(IServiceCollection services)
    {
        if (!services.Any(s => s.ServiceType == typeof(ISnapshotStore)))
        {
            throw new InvalidOperationException("Snapshotting requires an ISnapshotStore.");
        }
    }
}
