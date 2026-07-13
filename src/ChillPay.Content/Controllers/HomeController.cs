using ChillPay.Content.Models;
using ChillPay.Content.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChillPay.Content.Controllers;

// หน้าเว็บตัวอย่าง (demo) แสดง QR code การชำระเงิน — ใช้ข้อมูลจำลอง ไม่ได้ผูกกับ transaction จริง
public class HomeController : Controller
{
    private readonly QrCodeService _qrCodeService;

    public HomeController(QrCodeService qrCodeService) => _qrCodeService = qrCodeService;

    public IActionResult Index()
    {
        var model = new PaymentViewModel
        {
            Amount = 1250.00m,
            DestinationAccount = "099-4-12345-6",
            Reference = "DEMO-INV-0001",
            Status = "Pending"
        };

        model.QrCodeBase64 = _qrCodeService.GeneratePngBase64(
            $"chillpay-pay://demo?amount={model.Amount:F2}&account={model.DestinationAccount}&ref={model.Reference}");

        return View(model);
    }
}
