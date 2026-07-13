using ChillPay.Content.Controllers;
using ChillPay.Content.Models;
using ChillPay.Content.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace ChillPay.Content.UnitTests;

public class HomeControllerTests
{
    [Fact]
    public void Index_ReturnsViewWithDemoPaymentData()
    {
        var controller = new HomeController(new QrCodeService());

        var result = controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<PaymentViewModel>(view.Model);
        Assert.Equal(1250.00m, model.Amount);
        Assert.Equal("099-4-12345-6", model.DestinationAccount);
        Assert.Equal("DEMO-INV-0001", model.Reference);
        Assert.Equal("Pending", model.Status);
        Assert.NotEmpty(model.QrCodeBase64);
    }
}
