using EasyNetQ;
using Publisher.Models;
using Publisher.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddEasyNetQ(builder.Configuration.GetValue<string>("RabbitMq:ConnectionString")!);
builder.Services.AddSingleton<IRabbitMqService, RabbitMqService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.DisplayRequestDuration();
        c.EnableFilter();
    });
}

app.MapPost("/api/messages", async (MessageRequest request, IRabbitMqService rabbitMqService) =>
{
    try
    {
        await rabbitMqService.PublishMessage(request.Content);
        return Results.Ok(new { message = "Message published successfully" });
    }
    catch (Exception)
    {
        return Results.StatusCode(503);
    }
});

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.Run();
