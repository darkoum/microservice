using QRCoder;

namespace ChillPay.Content.Services;

public class QrCodeService
{
    public string GeneratePngBase64(string payload, int pixelsPerModule = 10)
    {
        var qrGenerator = new QRCodeGenerator();
        var qrCodeData = qrGenerator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        var pngQrCode = new PngByteQRCode(qrCodeData);
        var bytes = pngQrCode.GetGraphic(pixelsPerModule);
        return Convert.ToBase64String(bytes);
    }
}
