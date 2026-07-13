using System.Net.Http.Json;

namespace ChillPay.Worker.ExternalServices;

public record BankStatusResult(bool IsResolved, bool Success, string? FailureReason);

// Worker เรียก endpoint เช็คสถานะของธนาคาร (แยกจาก webhook ที่ BankInterface รับ)
// ใช้เป็น fallback เผื่อ webhook หลุด/ไม่มาถึง
public class BankStatusCheckClient
{
    private readonly HttpClient _http;
    private readonly ILogger<BankStatusCheckClient> _logger;

    public BankStatusCheckClient(HttpClient http, ILogger<BankStatusCheckClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<BankStatusResult> CheckStatusAsync(string bankReferenceId, CancellationToken ct)
    {
        try
        {
            var response = await _http.GetFromJsonAsync<BankStatusApiResponse>(
                $"/api/transfer-status/{bankReferenceId}", ct);

            if (response is null || response.Status == "pending")
                return new BankStatusResult(false, false, null);

            return new BankStatusResult(true, response.Status == "success", response.FailureReason);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to check bank status for {Ref}", bankReferenceId);
            return new BankStatusResult(false, false, null);
        }
    }

    private record BankStatusApiResponse(string Status, string? FailureReason);
}
