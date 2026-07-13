using ChillPay.Core.DTOs;
using ChillPay.Core.Services;
using ChillPay.Internal.Controllers;
using ChillPay.Internal.ExternalServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ChillPay.Internal.UnitTests;

public class TransactionsControllerTests
{
    private static TransactionDto SampleDto(Guid id) =>
        new(id, "BANK-REF-001", 100m, "123456789", "Pending", null, DateTime.UtcNow, null);

    private static BankGatewayClient CreateBankGatewayClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://bank-sandbox.example.com") };
        return new BankGatewayClient(httpClient, Mock.Of<ILogger<BankGatewayClient>>());
    }

    [Fact]
    public async Task Create_BankGatewayUnreachable_StillReturnsCreatedAtAction()
    {
        // regression test: ก่อนหน้านี้ network exception จาก bank gateway ทำให้ request
        // ทั้งเส้นพัง 500 ทั้งที่ transaction ถูกสร้างสำเร็จแล้วในฐานข้อมูล
        var id = Guid.NewGuid();
        var serviceMock = new Mock<ITransactionService>();
        serviceMock
            .Setup(s => s.CreateAsync(It.IsAny<CreateTransactionRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SampleDto(id));

        var bankGateway = CreateBankGatewayClient(new ThrowingHttpMessageHandler());
        var controller = new TransactionsController(
            serviceMock.Object, bankGateway, Mock.Of<ILogger<TransactionsController>>());

        var result = await controller.Create(new CreateTransactionRequest("BANK-REF-001", 100m, "123456789"), default);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(id, ((TransactionDto)created.Value!).Id);
    }
}
