using ChillPay.Content.Clients;
using ChillPay.Content.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient<InternalApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["InternalApi:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddSingleton<QrCodeService>();
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
