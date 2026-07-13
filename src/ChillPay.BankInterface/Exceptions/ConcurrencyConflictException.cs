namespace ChillPay.Core.Exceptions;

// เกิดเมื่อ BankInterface (webhook) กับ Worker (polling) พยายามอัปเดต
// Transaction เดียวกันพร้อมกัน — ตัว RowVersion ใน Transaction entity จะชนกัน
// แล้ว EF Core โยน DbUpdateConcurrencyException ซึ่ง Repository จะแปลงมาเป็น exception นี้
public class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message) : base(message) { }
}
