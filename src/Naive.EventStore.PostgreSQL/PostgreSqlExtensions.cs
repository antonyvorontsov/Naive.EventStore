using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Naive.EventStore.Configuration;
using Npgsql;

namespace Naive.EventStore.PostgreSQL;

public static class PostgreSqlExtensions
{
    // Keep the DI-owned pool separate from any NpgsqlDataSource registered by the host.
    private static readonly object EventStoreDataSourceKey = new();

    /// <summary>Creates a pooled data source managed by the application's service provider.</summary>
    public static EventStoreBuilder UsePostgreSql(this EventStoreBuilder builder, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        var settings = new NpgsqlConnectionStringBuilder(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.Host, nameof(connectionString));
        RegisterStores(builder.Services);
        builder.Services.AddKeyedSingleton(
            EventStoreDataSourceKey,
            (_, _) => NpgsqlDataSource.Create(connectionString));
        builder.Services.AddSingleton<IEventStoreConnectionFactory>(sp =>
            new DefaultConnectionFactory(sp.GetRequiredKeyedService<NpgsqlDataSource>(EventStoreDataSourceKey)));
        return builder;
    }

    /// <summary>Uses a data source that remains owned by the caller.</summary>
    public static EventStoreBuilder UsePostgreSql(this EventStoreBuilder builder, NpgsqlDataSource dataSource)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        RegisterStores(builder.Services);
        builder.Services.AddSingleton<IEventStoreConnectionFactory>(new DefaultConnectionFactory(dataSource));
        return builder;
    }

    /// <summary>Uses a scoped connection factory that can route by stream Id.</summary>
    public static EventStoreBuilder UsePostgreSql<TFactory>(this EventStoreBuilder builder)
        where TFactory : class, IEventStoreConnectionFactory
    {
        RegisterStores(builder.Services);
        builder.Services.AddScoped<IEventStoreConnectionFactory, TFactory>();
        return builder;
    }

    private static void RegisterStores(IServiceCollection services)
    {
        if (services.Any(s => s.ServiceType == typeof(IEventStoreConnectionFactory)))
        {
            throw new InvalidOperationException("The PostgreSQL connection factory is already configured.");
        }

        services.TryAddScoped<IEventStore, PostgresEventStore>();
        services.TryAddScoped<ISnapshotStore, PostgresSnapshotStore>();
    }
}
