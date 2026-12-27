# Files and namespaces

- Give each top-level class, interface, record, struct and enum its own file named after the type. Related generic and non-generic variants may share a file.
- Match the namespace to the project and its folders. Keep private nested types with their owner. A small family of domain events may share a static wrapper.
- Group types by responsibility. Keep aggregates, events, converters and SQL parameters easy to locate.
- Use partial classes only for a clear split. For example, link `RepositoryTests.SaveAsync.cs` to `RepositoryTests.cs` with `DependentUpon` when splitting by method.

## ✅ Do

```csharp
// Configuration/SnapshotOptions.cs
using Microsoft.Extensions.Logging;

namespace Naive.EventStore.Configuration;

public sealed class SnapshotOptions
{
    public LogLevel LogLevel { get; set; } = LogLevel.Warning;
}
```

## ❌ Avoid

```csharp
// Configuration/Helpers.cs
namespace Naive.EventStore;

public sealed class SnapshotOptions { }
public sealed class EventStoreBuilder { }
```

A reader looking for the options should be able to predict the filename and namespace.
