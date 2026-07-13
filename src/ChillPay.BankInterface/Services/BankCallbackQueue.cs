using System.Threading.Channels;
using ChillPay.BankInterface.Models;

namespace ChillPay.BankInterface.Services;

// In-memory queue ระหว่าง controller (producer) กับ BankCallbackProcessor (consumer)
// หมายเหตุ: เป็น in-memory ล้วนๆ ถ้า process ตายก่อนประมวลผล item จะหาย —
// ยอมรับได้เพราะ Worker (polling) เป็น fallback เช็คสถานะจากธนาคารซ้ำอยู่แล้ว
public class BankCallbackQueue
{
    private readonly Channel<BankCallbackPayload> _channel = Channel.CreateUnbounded<BankCallbackPayload>();

    public void Enqueue(BankCallbackPayload payload) => _channel.Writer.TryWrite(payload);

    public IAsyncEnumerable<BankCallbackPayload> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}
