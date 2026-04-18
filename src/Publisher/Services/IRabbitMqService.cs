namespace Publisher.Services;

public interface IRabbitMqService
{
    Task PublishMessage(string message);
}
