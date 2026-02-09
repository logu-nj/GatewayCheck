using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Load ocelot.json
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// Register Ocelot
builder.Services.AddOcelot();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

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

await app.UseOcelot();

app.Run();

