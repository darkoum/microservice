namespace ChillPay.BankInterface.Models;

public record BankCallbackPayload(string BankReferenceId, bool Success, string? FailureReason);
