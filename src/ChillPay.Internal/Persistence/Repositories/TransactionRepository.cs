using ChillPay.Core.Entities;
using ChillPay.Core.Enums;
using ChillPay.Core.Exceptions;
using ChillPay.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChillPay.Infrastructure.Persistence.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly AppDbContext _context;

    public TransactionRepository(AppDbContext context) => _context = context;

    public async Task<Transaction?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _context.Transactions.FindAsync([id], ct);

    public async Task<Transaction?> GetByBankReferenceIdAsync(string bankReferenceId, CancellationToken ct = default)
        => await _context.Transactions
            .FirstOrDefaultAsync(t => t.BankReferenceId == bankReferenceId, ct);

    public async Task<IEnumerable<Transaction>> GetPendingAsync(CancellationToken ct = default)
        => await _context.Transactions
            .Where(t => t.Status == TransactionStatus.Pending)
            .AsNoTracking()
            .ToListAsync(ct);

    public async Task AddAsync(Transaction transaction, CancellationToken ct = default)
    {
        await _context.Transactions.AddAsync(transaction, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Transaction transaction, CancellationToken ct = default)
    {
        try
        {
            _context.Transactions.Update(transaction);
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // BankInterface กับ Worker พยายามอัปเดต record เดียวกันพร้อมกัน
            // RowVersion ไม่ตรง -> ให้ Service ชั้นบน retry (อ่านใหม่แล้วเช็ค status อีกที)
            throw new ConcurrencyConflictException(
                $"Transaction {transaction.Id} was modified by another process");
        }
    }
}
