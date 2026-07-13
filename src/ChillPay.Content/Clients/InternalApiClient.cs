using System.Net.Http.Json;
using ChillPay.Content.DTOs;

namespace ChillPay.Content.Clients;

public class InternalApiClient
{
    private readonly HttpClient _http;
    private readonly ILogger<InternalApiClient> _logger;

    public InternalApiClient(HttpClient http, ILogger<InternalApiClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<TransactionViewModel?> GetTransactionAsync(Guid id, CancellationToken ct)
    {
        var response = await _http.GetAsync($"/api/transactions/{id}", ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Internal API returned {Status} for transaction {Id}", response.StatusCode, id);
            return null;
        }

        // Internal ส่ง TransactionDto (Core.DTOs) มา — Content deserialize เข้า
        // TransactionViewModel ของตัวเอง (field ตรงกันพอ แค่ตัด field ที่ไม่ต้องแสดง)
        return await response.Content.ReadFromJsonAsync<TransactionViewModel>(cancellationToken: ct);
    }
}
