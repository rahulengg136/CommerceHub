namespace OrderService.Infrastructure;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMQ";

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } = "guest";

    public string Password { get; set; } = "guest";

    public string Exchange { get; set; } = "commercehub.events";

    public string OrderPlacedRoutingKey { get; set; } = "order.placed";

    public bool Enabled { get; set; } = true;
}