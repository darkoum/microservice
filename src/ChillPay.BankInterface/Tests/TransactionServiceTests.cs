using ChillPay.Core.Entities;
using ChillPay.Core.Enums;
using ChillPay.Core.Exceptions;
using ChillPay.Core.Interfaces;
using ChillPay.Core.Services;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ChillPay.Core.UnitTests;

public class TransactionServiceTests
{
    private static Transaction CreateSampleTransaction()
        => Transaction.Create("BANK-REF-001", 1000m, "1234567890");

    [Fact]
    public async Task UpdateStatusAsync_PendingTransaction_MarksSuccess()
    {
        var transaction = CreateSampleTransaction();
        var repoMock = new Mock<ITransactionRepository>();
        repoMock.Setup(r => r.GetByIdAsync(transaction.Id, default)).ReturnsAsync(transaction);

        var service = new TransactionService(repoMock.Object, Mock.Of<ILogger<TransactionService>>());

        await service.UpdateStatusAsync(transaction.Id, TransactionStatus.Success, null);

        repoMock.Verify(r => r.UpdateAsync(
            It.Is<Transaction>(t => t.Status == TransactionStatus.Success), default), Times.Once);
    }

    [Fact]
    public async Task UpdateStatusAsync_AlreadyResolved_SkipsWithoutError()
    {
        // จำลองสถานการณ์ BankInterface กับ Worker แข่งกัน — คนแรกทำสำเร็จไปแล้ว
        var transaction = CreateSampleTransaction();
        transaction.MarkAsSuccess();

        var repoMock = new Mock<ITransactionRepository>();
        repoMock.Setup(r => r.GetByIdAsync(transaction.Id, default)).ReturnsAsync(transaction);

        var service = new TransactionService(repoMock.Object, Mock.Of<ILogger<TransactionService>>());

        await service.UpdateStatusAsync(transaction.Id, TransactionStatus.Failed, "late callback");

        // ไม่ควรมีการเรียก UpdateAsync ซ้ำ เพราะ status ไม่ใช่ Pending แล้ว
        repoMock.Verify(r => r.UpdateAsync(It.IsAny<Transaction>(), default), Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_NotFound_ThrowsNotFoundException()
    {
        var repoMock = new Mock<ITransactionRepository>();
        repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), default))
            .ReturnsAsync((Transaction?)null);

        var service = new TransactionService(repoMock.Object, Mock.Of<ILogger<TransactionService>>());

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.UpdateStatusAsync(Guid.NewGuid(), TransactionStatus.Success, null));
    }

    [Fact]
    public async Task CreateAsync_DuplicateBankReferenceId_ThrowsBusinessRuleException()
    {
        var existing = CreateSampleTransaction();
        var repoMock = new Mock<ITransactionRepository>();
        repoMock.Setup(r => r.GetByBankReferenceIdAsync("BANK-REF-001", default))
            .ReturnsAsync(existing);

        var service = new TransactionService(repoMock.Object, Mock.Of<ILogger<TransactionService>>());

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(
            new Core.DTOs.CreateTransactionRequest("BANK-REF-001", 500m, "999999")));
    }
}
