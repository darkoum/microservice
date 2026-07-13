using ChillPay.Core.Common;
using ChillPay.Core.Enums;
using ChillPay.Core.Exceptions;

namespace ChillPay.Core.Entities;

// Entity นี้ถูกแก้ไขโดย 3 service: Internal (สร้าง), BankInterface (webhook),
// Worker (polling) — ทุก status transition rule ต้องอยู่ที่นี่ที่เดียว
// เพื่อกันไม่ให้แต่ละ service มี rule ไม่ตรงกัน
public class Transaction : BaseEntity
{
    public string BankReferenceId { get; private set; } = default!;
    public decimal Amount { get; private set; }
    public string DestinationAccount { get; private set; } = default!;
    public TransactionStatus Status { get; private set; }
    public string? FailureReason { get; private set; }

    // Optimistic concurrency token — สำคัญมากเพราะ BankInterface กับ Worker
    // อาจพยายามอัปเดต record เดียวกันพร้อมกัน (webhook มาพอดีตอน polling กำลังทำงาน)
    // SQL Server rowversion column — database generate ค่าให้เองทุกครั้งที่ row เปลี่ยน
    public byte[] RowVersion { get; private set; } = default!;

    private Transaction() { }

    public static Transaction Create(string bankReferenceId, decimal amount, string destinationAccount)
    {
        if (string.IsNullOrWhiteSpace(bankReferenceId))
            throw new ArgumentException("BankReferenceId is required");
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive");
        if (string.IsNullOrWhiteSpace(destinationAccount))
            throw new ArgumentException("DestinationAccount is required");

        return new Transaction
        {
            BankReferenceId = bankReferenceId,
            Amount = amount,
            DestinationAccount = destinationAccount,
            Status = TransactionStatus.Pending
        };
    }

    public void MarkAsSuccess()
    {
        if (Status != TransactionStatus.Pending)
            throw new BusinessRuleException(
                $"Cannot mark transaction {Id} as success from status {Status}");

        Status = TransactionStatus.Success;
        Touch();
    }

    public void MarkAsFailed(string reason)
    {
        if (Status != TransactionStatus.Pending)
            throw new BusinessRuleException(
                $"Cannot mark transaction {Id} as failed from status {Status}");

        Status = TransactionStatus.Failed;
        FailureReason = reason;
        Touch();
    }
}
