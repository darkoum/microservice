using ChillPay.BankInterface.Controllers;
using ChillPay.BankInterface.Models;
using ChillPay.BankInterface.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ChillPay.BankInterface.UnitTests;

public class BankWebhookControllerTests
{
    private static BankWebhookController CreateController(BankCallbackQueue queue)
        => new(queue, Mock.Of<ILogger<BankWebhookController>>());

    [Fact]
    public void ReceivePaymentResult_MissingBankReferenceId_ReturnsBadRequest()
    {
        var controller = CreateController(new BankCallbackQueue());

        var result = controller.ReceivePaymentResult(new BankCallbackPayload("", true, null));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void ReceivePaymentResult_FailedWithoutReason_ReturnsBadRequest()
    {
        var controller = CreateController(new BankCallbackQueue());

        var result = controller.ReceivePaymentResult(new BankCallbackPayload("REF-001", false, null));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task ReceivePaymentResult_ValidPayload_ReturnsOkAndEnqueues()
    {
        var queue = new BankCallbackQueue();
        var controller = CreateController(queue);
        var payload = new BankCallbackPayload("REF-001", true, null);

        var result = controller.ReceivePaymentResult(payload);

        Assert.IsType<OkResult>(result);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var enumerator = queue.ReadAllAsync(cts.Token).GetAsyncEnumerator(cts.Token);
        Assert.True(await enumerator.MoveNextAsync());
        Assert.Equal(payload, enumerator.Current);
    }
}
