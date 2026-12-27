using System.Threading;
using Xunit;

namespace Naive.EventStore.IntegrationTests.Infrastructure;

internal static class TestTimeout
{
    public const int Milliseconds = 1000;

    public static CancellationTokenSource Start()
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        source.CancelAfter(Milliseconds);
        return source;
    }
}
