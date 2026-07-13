using ChillPay.Core.DTOs;
using ChillPay.Core.Enums;

namespace ChillPay.Core.Services;

public interface ITransactionService
{
    Task<TransactionDto> CreateAsync(CreateTransactionRequest request, CancellationToken ct = default);
    Task<TransactionDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<TransactionDto>> GetPendingAsync(CancellationToken ct = default);

    // เรียกจากทั้ง BankInterface (webhook) และ Worker (polling)
    // rule เดียวกัน กันชนกันด้วย retry + optimistic concurrency
    Task UpdateStatusAsync(Guid id, TransactionStatus newStatus, string? reason, CancellationToken ct = default);
}
