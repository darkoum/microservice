using ChillPay.Content.Services;
using Xunit;

namespace ChillPay.Content.UnitTests;

public class QrCodeServiceTests
{
    [Fact]
    public void GeneratePngBase64_ReturnsValidPngBytes()
    {
        var service = new QrCodeService();

        var base64 = service.GeneratePngBase64("chillpay-pay://demo?amount=100.00");
        var bytes = Convert.FromBase64String(base64);

        // PNG file signature: 89 50 4E 47 0D 0A 1A 0A
        byte[] pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        Assert.Equal(pngSignature, bytes.Take(8).ToArray());
    }

    [Fact]
    public void GeneratePngBase64_DifferentPayloads_ProduceDifferentOutput()
    {
        var service = new QrCodeService();

        var base64A = service.GeneratePngBase64("payload-a");
        var base64B = service.GeneratePngBase64("payload-b");

        Assert.NotEqual(base64A, base64B);
    }
}
