using System.Net;
using ChillPay.BankInterface.ExternalServices;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ChillPay.BankInterface.UnitTests;

public class PaymentNotificationClientTests
{
    private static PaymentNotificationClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://partner.example.com") };
        return new PaymentNotificationClient(httpClient, Mock.Of<ILogger<PaymentNotificationClient>>());
    }

    private static PaymentNotificationPayload SamplePayload() =>
        new(Guid.NewGuid(), 100m, "123456789", "Success", null);

    [Fact]
    public async Task NotifyAsync_SuccessResponse_DoesNotThrow()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));

        await client.NotifyAsync(SamplePayload(), default);
    }

    [Fact]
    public async Task NotifyAsync_NonSuccessStatusCode_DoesNotThrow()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        await client.NotifyAsync(SamplePayload(), default);
    }

    [Fact]
    public async Task NotifyAsync_NetworkFailure_DoesNotThrow()
    {
        // ยังไม่มี endpoint จริง (placeholder URL) — ต้องไม่ทำให้ background processor ล้ม
        var client = CreateClient(new ThrowingHttpMessageHandler());

        await client.NotifyAsync(SamplePayload(), default);
    }
}
