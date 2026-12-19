using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection is missing.");

builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Email abstraction: stub in dev; swap for real provider (SendGrid/SMTP/ACS) when credentials are supplied.
builder.Services.AddTransient<IEmailService, StubEmailService>();
// SMS is disabled until credentials are supplied.
builder.Services.AddTransient<ISmsService, DisabledSmsService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("DevOpsInsiderTrustCors", policy =>
    {
        policy
            .WithOrigins(builder.Configuration["Cors:AllowedOrigins"]?.Split(";", StringSplitOptions.RemoveEmptyEntries)
                ?? Array.Empty<string>())
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    if (!context.Request.Headers.ContainsKey("X-Correlation-ID"))
        context.Request.Headers.Append("X-Correlation-ID", System.Diagnostics.Activity.Current?.Id ?? context.TraceIdentifier);
    await next();
});

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/problem+json";
        var ex = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>()?.Error;
        await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
        {
            type = "https://devopsinsidertrust.com/problems/server-error",
            title = "An unexpected error occurred",
            status = 500,
            traceId = context.TraceIdentifier,
            detail = app.Environment.IsDevelopment() ? ex?.Message : null
        }));
    });
});

app.UseCors("DevOpsInsiderTrustCors");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
