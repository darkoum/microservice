using ChillPay.BankInterface.Models;
using ChillPay.BankInterface.Services;
using Xunit;

namespace ChillPay.BankInterface.UnitTests;

public class BankCallbackQueueTests
{
    [Fact]
    public async Task Enqueue_ThenReadAllAsync_YieldsSamePayload()
    {
        var queue = new BankCallbackQueue();
        var payload = new BankCallbackPayload("REF-001", true, null);

        queue.Enqueue(payload);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var enumerator = queue.ReadAllAsync(cts.Token).GetAsyncEnumerator(cts.Token);
        Assert.True(await enumerator.MoveNextAsync());
        Assert.Equal(payload, enumerator.Current);
    }
}
