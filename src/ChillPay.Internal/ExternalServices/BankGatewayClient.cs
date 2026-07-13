using System.Net.Http.Json;

namespace ChillPay.Internal.ExternalServices;

// รับผิดชอบส่งข้อมูลรายการไปสร้างที่ธนาคารปลายทาง
// (จุดที่ Internal ทำหน้าที่หลักตามที่ระบุ: "เตรียมข้อมูลและส่งข้อมูลไปสร้างรายการธนาคารปลายทาง")
public class BankGatewayClient
{
    private readonly HttpClient _http;
    private readonly ILogger<BankGatewayClient> _logger;

    public BankGatewayClient(HttpClient http, ILogger<BankGatewayClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<bool> SubmitTransactionAsync(
        Guid transactionId, decimal amount, string destinationAccount, CancellationToken ct)
    {
        var payload = new
        {
            reference = transactionId,
            amount,
            destinationAccount
        };

        try
        {
            var response = await _http.PostAsJsonAsync("/api/create-transfer", payload, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Bank gateway rejected transaction {Id} with status {Status}",
                    transactionId, response.StatusCode);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to submit transaction {Id} to bank gateway", transactionId);
            return false;
        }
    }
}
