namespace ChillPay.Content.DTOs;

// DTO ของ Content เอง ไม่ได้ใช้ ChillPay.Core.DTOs เพราะ Content ไม่ reference Core
// รับข้อมูลจาก Internal API แล้ว map เข้ามาที่นี่
public record TransactionViewModel(
    Guid Id,
    decimal Amount,
    string DestinationAccount,
    string Status,
    DateTime CreatedAt);
