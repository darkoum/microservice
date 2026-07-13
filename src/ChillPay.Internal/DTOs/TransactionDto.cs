namespace ChillPay.Core.DTOs;

public record TransactionDto(
    Guid Id,
    string BankReferenceId,
    decimal Amount,
    string DestinationAccount,
    string Status,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
