using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


// ---------------- NORMAL API ----------------
app.MapGet("/api/service-b/hello", () =>
{
    return new
    {
        Service = "Service B",
        Message = "Hello from Service B"
    };
});


// ---------------- SSE ENDPOINT ----------------
app.MapGet("/api/service-b/events", async (
    HttpContext context,
    ILogger<Program> logger,
    CancellationToken ct) =>
{
    context.Response.Headers.Add("Content-Type", "text/event-stream");
    context.Response.Headers.Add("Cache-Control", "no-cache");
    context.Response.Headers.Add("Connection", "keep-alive");
    context.Response.Headers.Add("X-Accel-Buffering", "no"); // important for Nginx / Gateway

    logger.LogInformation("SSE connection started");

    await context.Response.Body.FlushAsync(ct);

    try
    {
        while (!ct.IsCancellationRequested)
        {
            var data = $"data: ping {DateTime.UtcNow:O}\n\n";
            await context.Response.WriteAsync(data, ct);
            await context.Response.Body.FlushAsync(ct);

            logger.LogInformation("SSE ping sent");

            await Task.Delay(5000, ct);
        }
    }
    catch (OperationCanceledException)
    {
        logger.LogInformation("SSE client disconnected");
    }
});

app.Run("https://localhost:6002");
