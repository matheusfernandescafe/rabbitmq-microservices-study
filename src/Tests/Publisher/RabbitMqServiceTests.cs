using EasyNetQ;
using NSubstitute;
using Publisher.Models;
using Publisher.Services;

namespace Tests.Publisher;

public class RabbitMqServiceTests
{
    [Fact]
    public async Task PublishMessage_CallsPublishAsyncWithCorrectMessageEvent()
    {
        var bus = Substitute.For<IBus>();
        var pubSub = Substitute.For<IPubSub>();
        bus.PubSub.Returns(pubSub);

        var service = new RabbitMqService(bus);

        await service.PublishMessage("hello world");

        await pubSub.Received(1).PublishAsync(
            Arg.Is<MessageEvent>(m => m.Content == "hello world" && !string.IsNullOrEmpty(m.Timestamp)),
            Arg.Any<CancellationToken>()
        );
    }

    [Fact]
    public void MessageRequest_Serialization_RoundTrips()
    {
        var request = new MessageRequest("Hello RabbitMQ");

        var json = System.Text.Json.JsonSerializer.Serialize(request);
        var deserialized = System.Text.Json.JsonSerializer.Deserialize<MessageRequest>(json);

        Assert.NotNull(deserialized);
        Assert.Equal("Hello RabbitMQ", deserialized.Content);
    }
}
