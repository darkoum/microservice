using ChillPay.BankInterface.Models;
using ChillPay.BankInterface.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChillPay.BankInterface.Controllers;

[ApiController]
[Route("api/webhook")]
public class BankWebhookController : ControllerBase
{
    private readonly BankCallbackQueue _queue;
    private readonly ILogger<BankWebhookController> _logger;

    public BankWebhookController(BankCallbackQueue queue, ILogger<BankWebhookController> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    [HttpPost("payment-result")]
    public IActionResult ReceivePaymentResult([FromBody] BankCallbackPayload payload)
    {
        // TODO: verify signature/HMAC จากธนาคารตรงนี้ก่อนเชื่อ payload เสมอ
        // ห้ามอัปเดต transaction จาก request ที่ไม่ผ่านการ verify

        if (string.IsNullOrWhiteSpace(payload.BankReferenceId))
            return BadRequest("bankReferenceId is required");

        if (!payload.Success && string.IsNullOrWhiteSpace(payload.FailureReason))
            return BadRequest("failureReason is required when success is false");

        _logger.LogInformation(
            "Received bank callback for reference {Ref}, success={Success}",
            payload.BankReferenceId, payload.Success);

        // ตอบกลับธนาคารทันที — DB update (+ ยิง external API ต่อ) ไปทำใน background
        // (BankCallbackProcessor) หมายเหตุ: จุดนี้จึงไม่รู้ผลลัพธ์ตอน response ว่า
        // reference มีอยู่จริงไหม (ถ้าไม่รู้จัก จะเห็นแค่ log warning ฝั่ง background)
        _queue.Enqueue(payload);

        return Ok();
    }
}
