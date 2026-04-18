using EasyNetQ;
using MessageConsumer.Models;

namespace MessageConsumer.Services;

public class OrderConsumerService : BackgroundService
{
    private readonly IBus _bus;
    private readonly ILogger<OrderConsumerService> _logger;

    public OrderConsumerService(IBus bus, ILogger<OrderConsumerService> logger)
    {
        _bus = bus;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Order Consumer Service started");

        await _bus.PubSub.SubscribeAsync<OrderMessage>(
            "order_subscription",
            HandleOrderMessage,
            cancellationToken: stoppingToken
        );

        _logger.LogInformation("Subscribed to OrderMessage");
    }

    private void HandleOrderMessage(OrderMessage message)
    {
        _logger.LogInformation(
            "Order received - OrderId: {OrderId}, Customer: {CustomerName}, Amount: {TotalAmount}, CreatedAt: {CreatedAt}",
            message.OrderId,
            message.CustomerName,
            message.TotalAmount,
            message.CreatedAt
        );

        // Aqui você pode processar a mensagem (salvar no banco, enviar email, etc.)
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Order Consumer Service stopping");
        _bus.Dispose();
        await base.StopAsync(cancellationToken);
    }
}
