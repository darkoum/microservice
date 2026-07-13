using ChillPay.Core.Enums;
using ChillPay.Core.Interfaces;
using ChillPay.Core.Services;
using ChillPay.Worker.ExternalServices;

namespace ChillPay.Worker.BackgroundServices;

public class TransactionPollingJob : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TransactionPollingJob> _logger;

    public TransactionPollingJob(IServiceScopeFactory scopeFactory, ILogger<TransactionPollingJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // delay เล็กน้อยตอน startup รอ dependency (DB) พร้อมก่อน
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollPendingTransactionsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during transaction polling cycle");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task PollPendingTransactionsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<ITransactionRepository>();
        var service = scope.ServiceProvider.GetRequiredService<ITransactionService>();
        var bankClient = scope.ServiceProvider.GetRequiredService<BankStatusCheckClient>();

        var pending = await repo.GetPendingAsync(ct);
        var pendingList = pending.ToList();

        _logger.LogInformation("Polling {Count} pending transactions", pendingList.Count);

        foreach (var tx in pendingList)
        {
            ct.ThrowIfCancellationRequested();

            var result = await bankClient.CheckStatusAsync(tx.BankReferenceId, ct);
            if (!result.IsResolved)
                continue; // ยัง pending ที่ธนาคาร ข้ามไปเช็ครายการถัดไป

            var status = result.Success ? TransactionStatus.Success : TransactionStatus.Failed;

            // ถ้า BankInterface (webhook) resolve ไปพร้อมกันพอดี
            // UpdateStatusAsync จะ skip เองเพราะ status ไม่ใช่ Pending แล้ว
            await service.UpdateStatusAsync(tx.Id, status, result.FailureReason, ct);
        }
    }
}
