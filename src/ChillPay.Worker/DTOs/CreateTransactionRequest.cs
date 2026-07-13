namespace ChillPay.Core.DTOs;

public record CreateTransactionRequest(
    string BankReferenceId,
    decimal Amount,
    string DestinationAccount);
