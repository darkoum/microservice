using ChillPay.Core.Interfaces;

namespace ChillPay.Worker.BackgroundServices;

// Background job ตัวที่สอง — คนละ logic และคนละ loop interval จาก TransactionPollingJob
// ยังไม่ได้กำหนด threshold/รูปแบบการแจ้งเตือนจริง — scaffold ไว้ก่อน (อ่านอย่างเดียว ไม่แก้ status)
public class StaleTransactionAlertJob : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<StaleTransactionAlertJob> _logger;

    public StaleTransactionAlertJob(IServiceScopeFactory scopeFactory, ILogger<StaleTransactionAlertJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckStaleTransactionsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during stale-transaction check cycle");
            }

            await Task.Delay(CheckInterval, stoppingToken);
        }
    }

    private async Task CheckStaleTransactionsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<ITransactionRepository>();

        var pendingCount = (await repo.GetPendingAsync(ct)).Count();

        // TODO: กำหนด threshold ว่า Pending นานแค่ไหนถึงเรียกว่า "ค้าง" แล้วแยก log/alert
        // เฉพาะรายการที่เกิน threshold (ตอนนี้ log จำนวน pending ทั้งหมดไว้ก่อน)
        _logger.LogInformation("Stale-transaction check: {Count} pending transactions", pendingCount);
    }
}
