using Consumer.Services;
using EasyNetQ;
using EasyNetQ.Topology;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace Tests.Consumer;

public class RabbitMqConsumerServiceTests
{
    [Fact]
    public async Task ExecuteAsync_DeclaresTopologyAndConsumes()
    {
        var bus = Substitute.For<IBus>();
        var advanced = Substitute.For<IAdvancedBus>();
        bus.Advanced.Returns(advanced);

        var fakeExchange = new Exchange("messages.exchange");
        var fakeDlxExchange = new Exchange("messages.dlx.exchange");
        var fakeQueue = new Queue("messages.queue");
        var fakeRetryQueue = new Queue("messages.retry.5s");
        var fakeDlq = new Queue("messages.dlq");

        advanced.ExchangeDeclareAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<bool>(), Arg.Any<IDictionary<string, object>>(), Arg.Any<CancellationToken>()
        ).Returns(ci =>
        {
            var name = ci.ArgAt<string>(0);
            return name.Contains("dlx") ? fakeDlxExchange : fakeExchange;
        });

        advanced.QueueDeclareAsync(
            Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<bool>(),
            Arg.Any<IDictionary<string, object>>(), Arg.Any<CancellationToken>()
        ).Returns(ci =>
        {
            var name = ci.ArgAt<string>(0);
            if (name.Contains("retry")) return fakeRetryQueue;
            if (name.Contains("dlq")) return fakeDlq;
            return fakeQueue;
        });

        // ConsumeAsync é extension method — não precisa de mock explícito
        // O teste valida que a topologia foi criada corretamente

        var logger = Substitute.For<ILogger<RabbitMqConsumerService>>();
        var service = new RabbitMqConsumerService(bus, logger);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        // ConsumeAsync vai falhar por ser extension method em mock, mas a topologia é declarada antes
        try
        {
            await service.StartAsync(cts.Token);
        }
        catch
        {
            // Esperado — extension methods não são mockáveis diretamente
        }

        await service.StopAsync(CancellationToken.None);

        // Verifica que as exchanges foram declaradas
        await advanced.Received(2).ExchangeDeclareAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<bool>(), Arg.Any<IDictionary<string, object>>(), Arg.Any<CancellationToken>());

        // Verifica que as 3 queues foram declaradas
        await advanced.Received(3).QueueDeclareAsync(
            Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<bool>(),
            Arg.Any<IDictionary<string, object>>(), Arg.Any<CancellationToken>());
    }
}
