using EasyNetQ;
using Publisher.Models;
using System.Text;

namespace Publisher.Services;

public class RabbitMqService(IBus bus) : IRabbitMqService
{
    private readonly IBus _bus = bus;

    private const string ExchangeName = "messages.exchange";
    private const string RoutingKey = "messages.key";

    public async Task PublishMessage(string message)
    {
        try
        {
            var messageEvent = new MessageEvent
            {
                Content = message,
                Timestamp = DateTime.UtcNow.ToString("o")
            };

            var exchange = await _bus.Advanced.ExchangeDeclareAsync(
                ExchangeName, ExchangeType.Direct, durable: true);

            var json = System.Text.Json.JsonSerializer.Serialize(messageEvent);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = new MessageProperties
            {
                DeliveryMode = 2 // Persistent
            };

            await _bus.Advanced.PublishAsync(exchange, RoutingKey, true, properties, body);
        }
        catch (Exception exception)
        {
            throw new($"Error: {exception.GetBaseException().Message}, \nStackTrace: {exception.GetBaseException().StackTrace}");
        }
    }
}
