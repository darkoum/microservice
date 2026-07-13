using System.Net.Http.Json;

namespace ChillPay.BankInterface.ExternalServices;

public record PaymentNotificationPayload(
    Guid TransactionId,
    decimal Amount,
    string DestinationAccount,
    string Status,
    string? FailureReason);

// TODO: ยังไม่มี endpoint จริงของฝั่งภายนอก — ตอนนี้ยิงไปที่ ExternalNotify:BaseUrl
// ซึ่งเป็น placeholder ใน appsettings.json ต้องเปลี่ยนเป็น URL จริงก่อน deploy
// ยิงหลัง UpdateStatusAsync สำเร็จทุกครั้ง (ยังไม่ dedupe กรณี webhook/polling resolve
// พร้อมกันพอดี — อาจยิงซ้ำได้ ปรับทีหลังถ้าฝั่งภายนอกรับซ้ำไม่ได้)
public class PaymentNotificationClient
{
    private readonly HttpClient _http;
    private readonly ILogger<PaymentNotificationClient> _logger;

    public PaymentNotificationClient(HttpClient http, ILogger<PaymentNotificationClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task NotifyAsync(PaymentNotificationPayload payload, CancellationToken ct)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("/api/notify", payload, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "External notify returned {Status} for transaction {Id}",
                    response.StatusCode, payload.TransactionId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to notify external API for transaction {Id}", payload.TransactionId);
        }
    }
}
