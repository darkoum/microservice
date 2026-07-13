namespace ChillPay.Content.Models;

public class PaymentViewModel
{
    public decimal Amount { get; set; }
    public string DestinationAccount { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string QrCodeBase64 { get; set; } = string.Empty;
}
