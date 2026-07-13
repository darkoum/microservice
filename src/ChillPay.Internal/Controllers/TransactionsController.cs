using ChillPay.Core.DTOs;
using ChillPay.Core.Services;
using ChillPay.Internal.ExternalServices;
using Microsoft.AspNetCore.Mvc;

namespace ChillPay.Internal.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _service;
    private readonly BankGatewayClient _bankGateway;
    private readonly ILogger<TransactionsController> _logger;

    public TransactionsController(
        ITransactionService service, BankGatewayClient bankGateway, ILogger<TransactionsController> logger)
    {
        _service = service;
        _bankGateway = bankGateway;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<TransactionDto>> Create(CreateTransactionRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);

        var submitted = await _bankGateway.SubmitTransactionAsync(
            result.Id, result.Amount, result.DestinationAccount, ct);

        if (!submitted)
        {
            _logger.LogWarning("Failed to submit transaction {Id} to bank gateway", result.Id);
            // status ยังคงเป็น Pending — Worker (polling) หรือ retry job จะจัดการต่อ
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TransactionDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));
}
