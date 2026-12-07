using EventSalesDashboard.Api;
using EventSalesDashboard.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var allowFrontendOrigins = "frontend";
var rawOrigins = builder.Configuration["CORS_ALLOWED_ORIGINS"] ?? string.Empty;
var origins = rawOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy(allowFrontendOrigins,
        policy =>
        {
            policy.WithOrigins(origins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

builder.Services.AddInfrastructure();
builder.Services.AddAntiforgery();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseCors(allowFrontendOrigins);

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapEndpoints();

app.Run();
