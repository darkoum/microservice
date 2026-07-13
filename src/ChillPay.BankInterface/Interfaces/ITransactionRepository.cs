using ChillPay.Core.Entities;

namespace ChillPay.Core.Interfaces;

public interface ITransactionRepository
{
    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Transaction?> GetByBankReferenceIdAsync(string bankReferenceId, CancellationToken ct = default);
    Task<IEnumerable<Transaction>> GetPendingAsync(CancellationToken ct = default);
    Task AddAsync(Transaction transaction, CancellationToken ct = default);
    Task UpdateAsync(Transaction transaction, CancellationToken ct = default);
}
