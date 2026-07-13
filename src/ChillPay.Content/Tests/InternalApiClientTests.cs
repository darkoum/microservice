using System.Net;
using System.Net.Http.Json;
using ChillPay.Content.Clients;
using ChillPay.Content.DTOs;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ChillPay.Content.UnitTests;

public class InternalApiClientTests
{
    private static InternalApiClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://chillpay-internal:8080") };
        return new InternalApiClient(httpClient, Mock.Of<ILogger<InternalApiClient>>());
    }

    [Fact]
    public async Task GetTransactionAsync_SuccessResponse_ReturnsViewModel()
    {
        var id = Guid.NewGuid();
        var viewModel = new TransactionViewModel(id, 100m, "123456789", "Success", DateTime.UtcNow);
        var client = CreateClient(new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(viewModel)
        }));

        var result = await client.GetTransactionAsync(id, default);

        Assert.NotNull(result);
        Assert.Equal(id, result!.Id);
        Assert.Equal("Success", result.Status);
    }

    [Fact]
    public async Task GetTransactionAsync_NotFoundResponse_ReturnsNull()
    {
        var client = CreateClient(new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        var result = await client.GetTransactionAsync(Guid.NewGuid(), default);

        Assert.Null(result);
    }
}
