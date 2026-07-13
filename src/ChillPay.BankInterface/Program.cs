using ChillPay.BankInterface;
using ChillPay.BankInterface.BackgroundServices;
using ChillPay.BankInterface.ExternalServices;
using ChillPay.BankInterface.Services;
using ChillPay.Core.Interfaces;
using ChillPay.Core.Services;
using ChillPay.Infrastructure.Persistence;
using ChillPay.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<ITransactionService, TransactionService>();

builder.Services.AddSingleton<BankCallbackQueue>();
builder.Services.AddHostedService<BankCallbackProcessor>();

builder.Services.AddHttpClient<PaymentNotificationClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ExternalNotify:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseHttpsRedirection();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
