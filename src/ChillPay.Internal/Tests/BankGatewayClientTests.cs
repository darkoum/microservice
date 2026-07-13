using System.Net;
using ChillPay.Internal.ExternalServices;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ChillPay.Internal.UnitTests;

public class BankGatewayClientTests
{
    private static BankGatewayClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://bank-sandbox.example.com") };
        return new BankGatewayClient(httpClient, Mock.Of<ILogger<BankGatewayClient>>());
    }

    [Fact]
    public async Task SubmitTransactionAsync_SuccessResponse_ReturnsTrue()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));

        var result = await client.SubmitTransactionAsync(Guid.NewGuid(), 100m, "123456789", default);

        Assert.True(result);
    }

    [Fact]
    public async Task SubmitTransactionAsync_NonSuccessStatusCode_ReturnsFalse()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        var result = await client.SubmitTransactionAsync(Guid.NewGuid(), 100m, "123456789", default);

        Assert.False(result);
    }

    [Fact]
    public async Task SubmitTransactionAsync_NetworkFailure_ReturnsFalseInsteadOfThrowing()
    {
        // regression test: endpoint ที่ resolve DNS ไม่ได้ (เช่น placeholder sandbox URL)
        // เคยทำให้ request 500 ทั้งที่ transaction ถูกสร้างสำเร็จแล้วในฐานข้อมูล
        var client = CreateClient(new ThrowingHttpMessageHandler());

        var result = await client.SubmitTransactionAsync(Guid.NewGuid(), 100m, "123456789", default);

        Assert.False(result);
    }
}
