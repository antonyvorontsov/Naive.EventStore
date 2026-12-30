using Xunit;

namespace Naive.EventStore.IntegrationTests.Infrastructure;

[CollectionDefinition]
public sealed class DatabaseCollection : ICollectionFixture<Database>;
