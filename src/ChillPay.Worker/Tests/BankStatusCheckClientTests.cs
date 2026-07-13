using System.Net;
using System.Net.Http.Json;
using ChillPay.Worker.ExternalServices;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ChillPay.Worker.UnitTests;

public class BankStatusCheckClientTests
{
    private static BankStatusCheckClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://bank-sandbox.example.com") };
        return new BankStatusCheckClient(httpClient, Mock.Of<ILogger<BankStatusCheckClient>>());
    }

    private static HttpResponseMessage JsonResponse(object body) => new(HttpStatusCode.OK)
    {
        Content = JsonContent.Create(body)
    };

    [Fact]
    public async Task CheckStatusAsync_StatusPending_ReturnsNotResolved()
    {
        var client = CreateClient(new FakeHttpMessageHandler(
            _ => JsonResponse(new { Status = "pending", FailureReason = (string?)null })));

        var result = await client.CheckStatusAsync("REF-001", default);

        Assert.False(result.IsResolved);
    }

    [Fact]
    public async Task CheckStatusAsync_StatusSuccess_ReturnsResolvedSuccess()
    {
        var client = CreateClient(new FakeHttpMessageHandler(
            _ => JsonResponse(new { Status = "success", FailureReason = (string?)null })));

        var result = await client.CheckStatusAsync("REF-001", default);

        Assert.True(result.IsResolved);
        Assert.True(result.Success);
    }

    [Fact]
    public async Task CheckStatusAsync_StatusFailed_ReturnsResolvedFailureWithReason()
    {
        var client = CreateClient(new FakeHttpMessageHandler(
            _ => JsonResponse(new { Status = "failed", FailureReason = "insufficient funds" })));

        var result = await client.CheckStatusAsync("REF-001", default);

        Assert.True(result.IsResolved);
        Assert.False(result.Success);
        Assert.Equal("insufficient funds", result.FailureReason);
    }

    [Fact]
    public async Task CheckStatusAsync_NetworkFailure_ReturnsNotResolvedInsteadOfThrowing()
    {
        var client = CreateClient(new ThrowingHttpMessageHandler());

        var result = await client.CheckStatusAsync("REF-001", default);

        Assert.False(result.IsResolved);
    }
}
