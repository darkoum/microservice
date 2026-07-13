using ChillPay.Core.DTOs;
using ChillPay.Core.Entities;
using ChillPay.Core.Enums;
using ChillPay.Core.Exceptions;
using ChillPay.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace ChillPay.Core.Services;

public class TransactionService : ITransactionService
{
    private const int MaxRetries = 3;

    private readonly ITransactionRepository _repo;
    private readonly ILogger<TransactionService> _logger;

    public TransactionService(ITransactionRepository repo, ILogger<TransactionService> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    public async Task<TransactionDto> CreateAsync(CreateTransactionRequest request, CancellationToken ct = default)
    {
        var existing = await _repo.GetByBankReferenceIdAsync(request.BankReferenceId, ct);
        if (existing is not null)
            throw new BusinessRuleException($"Transaction with reference {request.BankReferenceId} already exists");

        var transaction = Transaction.Create(request.BankReferenceId, request.Amount, request.DestinationAccount);
        await _repo.AddAsync(transaction, ct);

        _logger.LogInformation("Transaction {Id} created for reference {Ref}", transaction.Id, transaction.BankReferenceId);
        return ToDto(transaction);
    }

    public async Task<TransactionDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var transaction = await _repo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Transaction {id} not found");
        return ToDto(transaction);
    }

    public async Task<IEnumerable<TransactionDto>> GetPendingAsync(CancellationToken ct = default)
    {
        var pending = await _repo.GetPendingAsync(ct);
        return pending.Select(ToDto);
    }

    public async Task UpdateStatusAsync(Guid id, TransactionStatus newStatus, string? reason, CancellationToken ct = default)
    {
        for (var attempt = 0; attempt < MaxRetries; attempt++)
        {
            var transaction = await _repo.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Transaction {id} not found");

            // ถ้ามีคนอื่น (BankInterface หรือ Worker) resolve ไปแล้วก่อนหน้า
            // ให้ skip เงียบ ๆ ไม่ throw เพราะไม่ใช่ error จริง แค่มาช้ากว่า
            if (transaction.Status != TransactionStatus.Pending)
            {
                _logger.LogInformation(
                    "Transaction {Id} already resolved as {Status}, skipping duplicate update",
                    id, transaction.Status);
                return;
            }

            try
            {
                if (newStatus == TransactionStatus.Success)
                    transaction.MarkAsSuccess();
                else
                    transaction.MarkAsFailed(reason ?? "Unknown reason");

                await _repo.UpdateAsync(transaction, ct);
                _logger.LogInformation("Transaction {Id} updated to {Status}", id, newStatus);
                return;
            }
            catch (ConcurrencyConflictException) when (attempt < MaxRetries - 1)
            {
                _logger.LogWarning(
                    "Concurrency conflict updating transaction {Id}, retry {Attempt}/{Max}",
                    id, attempt + 1, MaxRetries);
                await Task.Delay(50 * (attempt + 1), ct);
            }
        }

        throw new ConcurrencyConflictException(
            $"Failed to update transaction {id} after {MaxRetries} retries due to concurrent updates");
    }

    private static TransactionDto ToDto(Transaction t) => new(
        t.Id, t.BankReferenceId, t.Amount, t.DestinationAccount,
        t.Status.ToString(), t.FailureReason, t.CreatedAt, t.UpdatedAt);
}
