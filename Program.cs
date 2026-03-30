using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ProcurementApp.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

builder.Services.AddSingleton<WeatherForecastService>();
builder.Services.AddScoped<ICaseStudyApiClient, CaseStudyApiClient>();
builder.Services.AddScoped<ILocalOrderStorageService, LocalOrderStorageService>();
builder.Services.AddScoped<IOrderPersistenceService, HybridOrderPersistenceService>();

// Add DbContext
var dbPath = Path.Combine(AppContext.BaseDirectory, "procurement.db");
builder.Services.AddDbContext<ProcurementDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddHttpClient<ICaseStudyApiClient, CaseStudyApiClient>(client =>
{
    client.BaseAddress = new Uri("https://api.casestudy.enterbridge.com/");
    client.Timeout = TimeSpan.FromSeconds(25);
});

var app = builder.Build();

// Ensure database is created and migrations are applied
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProcurementDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}


app.UseStaticFiles();

app.UseRouting();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
