using EasyNetQ;
using MessageProducer.Models;
using Microsoft.AspNetCore.Mvc;

namespace MessageProducer.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly IBus _bus;
    private readonly ILogger<OrderController> _logger;

    public OrderController(IBus bus, ILogger<OrderController> logger)
    {
        _bus = bus;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
    {
        var orderId = Guid.NewGuid();
        var message = new OrderMessage(
            orderId,
            request.CustomerName,
            request.TotalAmount,
            DateTime.UtcNow
        );

        await _bus.PubSub.PublishAsync(message);
        
        _logger.LogInformation("Order published: {OrderId}", orderId);

        return Ok(new { OrderId = orderId, Message = "Order created and published successfully" });
    }
}

public record CreateOrderRequest(string CustomerName, decimal TotalAmount);
