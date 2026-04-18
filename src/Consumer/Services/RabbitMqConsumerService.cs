using Consumer.Models;
using EasyNetQ;
using System.Text;

namespace Consumer.Services;

public class RabbitMqConsumerService(IBus bus, ILogger<RabbitMqConsumerService> logger) : BackgroundService
{
    private readonly IBus _iBus = bus;
    private readonly ILogger<RabbitMqConsumerService> _logger = logger;
    private IAsyncDisposable? _consumer;

    private static readonly List<string> _receivedMessages = [];
    private static readonly object _lock = new();

    public static IReadOnlyList<string> ReceivedMessages
    {
        get { lock (_lock) { return _receivedMessages.ToList().AsReadOnly(); } }
    }

    private const string ExchangeName = "messages.exchange";
    private const string DlxExchangeName = "messages.dlx.exchange";
    private const string QueueName = "messages.queue";
    private const string RoutingKey = "messages.key";
    private const string RetryQueueName = "messages.retry.5s";
    private const string DlqName = "messages.dlq";
    private const int RetryTtlMs = 5000;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Exchanges
            var mainExchange = await _iBus.Advanced.ExchangeDeclareAsync(
                ExchangeName, ExchangeType.Direct, durable: true, cancellationToken: stoppingToken);

            var dlxExchange = await _iBus.Advanced.ExchangeDeclareAsync(
                DlxExchangeName, ExchangeType.Fanout, durable: true, cancellationToken: stoppingToken);

            // Main Queue (com DLX)
            var mainQueue = await _iBus.Advanced.QueueDeclareAsync(
                QueueName, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object>
                {
                    { "x-dead-letter-exchange", DlxExchangeName }
                },
                cancellationToken: stoppingToken);

            await _iBus.Advanced.BindAsync(mainExchange, mainQueue, RoutingKey, stoppingToken);

            // Retry Queue (com TTL)
            var retryQueue = await _iBus.Advanced.QueueDeclareAsync(
                RetryQueueName, durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object>
                {
                    { "x-message-ttl", RetryTtlMs },
                    { "x-dead-letter-exchange", ExchangeName },
                    { "x-dead-letter-routing-key", RoutingKey }
                },
                cancellationToken: stoppingToken);

            await _iBus.Advanced.BindAsync(dlxExchange, retryQueue, "", stoppingToken);

            // DLQ final
            var dlq = await _iBus.Advanced.QueueDeclareAsync(
                DlqName, durable: true, exclusive: false, autoDelete: false,
                cancellationToken: stoppingToken);

            await _iBus.Advanced.BindAsync(dlxExchange, dlq, "", stoppingToken);

            // Consumer
            _consumer = await _iBus.Advanced.ConsumeAsync(
                mainQueue,
                async (body, properties, info) =>
                {
                    try
                    {
                        var json = Encoding.UTF8.GetString(body.Span);
                        var message = System.Text.Json.JsonSerializer.Deserialize<MessageEvent>(json);

                        if (message is not null)
                        {
                            var timestamp = DateTime.TryParse(message.Timestamp, out var dt)
                                ? dt.ToString("HH:mm:ss")
                                : DateTime.Now.ToString("HH:mm");

                            var formatted = $"[{timestamp}] {message.Content}";

                            lock (_lock) { _receivedMessages.Add(formatted); }

                            _logger.LogInformation("Message received: {Content}", message.Content);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing message");
                        throw;
                    }
                },
                cfg => cfg.WithPrefetchCount(1));

            _logger.LogInformation("Consumer started on queue '{Queue}' with DLX/Retry/DLQ topology.", QueueName);
        }
        catch (Exception exception)
        {
            throw new($"Error: {exception.GetBaseException().Message}, \nStackTrace: {exception.GetBaseException().StackTrace}");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_consumer != null)
        {
            await _consumer.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
    }
}
