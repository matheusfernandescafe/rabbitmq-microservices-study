using Consumer.Services;
using EasyNetQ;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddEasyNetQ(builder.Configuration.GetValue<string>("RabbitMq:ConnectionString")!);
builder.Services.AddHostedService<RabbitMqConsumerService>();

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

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.MapGet("/messages", () => Results.Ok(RabbitMqConsumerService.ReceivedMessages));

app.Run();
