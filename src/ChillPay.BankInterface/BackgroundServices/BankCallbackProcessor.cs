using ChillPay.BankInterface.ExternalServices;
using ChillPay.BankInterface.Models;
using ChillPay.BankInterface.Services;
using ChillPay.Core.Enums;
using ChillPay.Core.Interfaces;
using ChillPay.Core.Services;

namespace ChillPay.BankInterface.BackgroundServices;

// ประมวลผล callback จากธนาคารแบบ background — controller ตอบกลับธนาคารทันทีโดยไม่รอ
// DB update เสร็จก่อน (กัน timeout ฝั่งธนาคารถ้า DB ช้า)
public class BankCallbackProcessor : BackgroundService
{
    private readonly BankCallbackQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BankCallbackProcessor> _logger;

    public BankCallbackProcessor(
        BankCallbackQueue queue, IServiceScopeFactory scopeFactory, ILogger<BankCallbackProcessor> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var payload in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessAsync(payload, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing bank callback for reference {Ref}", payload.BankReferenceId);
            }
        }
    }

    private async Task ProcessAsync(BankCallbackPayload payload, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<ITransactionRepository>();
        var service = scope.ServiceProvider.GetRequiredService<ITransactionService>();
        var notifier = scope.ServiceProvider.GetRequiredService<PaymentNotificationClient>();

        var transaction = await repo.GetByBankReferenceIdAsync(payload.BankReferenceId, ct);
        if (transaction is null)
        {
            _logger.LogWarning("Unknown bank reference {Ref} in callback", payload.BankReferenceId);
            return;
        }

        var status = payload.Success ? TransactionStatus.Success : TransactionStatus.Failed;

        // Service.UpdateStatusAsync มี retry + concurrency handling อยู่แล้ว
        // (ถ้า Worker ดัน update พร้อมกันพอดี จะ skip เองถ้ามีคนทำสำเร็จไปก่อน)
        await service.UpdateStatusAsync(transaction.Id, status, payload.FailureReason, ct);

        // ยิง API ภายนอกต่อหลัง update transaction เสร็จ
        await notifier.NotifyAsync(
            new PaymentNotificationPayload(
                transaction.Id, transaction.Amount, transaction.DestinationAccount,
                status.ToString(), payload.FailureReason),
            ct);
    }
}
