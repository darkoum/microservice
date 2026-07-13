using ChillPay.Content.Clients;
using Microsoft.AspNetCore.Mvc;

namespace ChillPay.Content.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DisplayController : ControllerBase
{
    private readonly InternalApiClient _internalApi;

    public DisplayController(InternalApiClient internalApi) => _internalApi = internalApi;

    [HttpGet("transactions/{id:guid}")]
    public async Task<IActionResult> GetTransaction(Guid id, CancellationToken ct)
    {
        var transaction = await _internalApi.GetTransactionAsync(id, ct);
        return transaction is null ? NotFound() : Ok(transaction);
    }
}
