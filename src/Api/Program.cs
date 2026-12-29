using Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Render tells the app which port to use in PORT
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://*:{port}");

// No retrying execution strategy: writes use explicit transactions
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// The built Angular app lives in wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// Does not touch the database, so uptime pings don't keep it awake
app.MapGet("/health", () => Results.Ok());

// Unknown API paths are 404; any other unknown path is an Angular route
app.Map("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
