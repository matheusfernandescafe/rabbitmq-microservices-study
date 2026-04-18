namespace MessageConsumer.Models;

public record OrderMessage(
    Guid OrderId,
    string CustomerName,
    decimal TotalAmount,
    DateTime CreatedAt
);
