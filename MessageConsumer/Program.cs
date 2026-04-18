using EasyNetQ;
using MessageConsumer.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configurar EasyNetQ
var rabbitMqConnection = builder.Configuration.GetConnectionString("RabbitMQ") 
    ?? "host=localhost;port=5672;username=guest;password=guest";

builder.Services.AddSingleton<IBus>(RabbitHutch.CreateBus(rabbitMqConnection));
builder.Services.AddHostedService<OrderConsumerService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
