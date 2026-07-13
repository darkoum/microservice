using ChillPay.Core.Interfaces;
using ChillPay.Core.Services;
using ChillPay.Infrastructure.Persistence;
using ChillPay.Infrastructure.Persistence.Repositories;
using ChillPay.Worker.BackgroundServices;
using ChillPay.Worker.ExternalServices;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<ITransactionService, TransactionService>();

builder.Services.AddHttpClient<BankStatusCheckClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["BankGateway:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddHostedService<TransactionPollingJob>();
builder.Services.AddHostedService<StaleTransactionAlertJob>();

var app = builder.Build();
app.Run();
