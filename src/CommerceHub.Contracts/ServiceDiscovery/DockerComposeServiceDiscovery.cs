namespace CommerceHub.Contracts.ServiceDiscovery;

/// <summary>
/// Stable Compose service names and base URLs for DNS-based discovery on <c>commercehub-net</c>.
/// Override via <c>DownstreamServices:*</c> or <c>RabbitMQ:Host</c> environment variables when needed.
/// </summary>
public static class DockerComposeServiceDiscovery
{
    public const int HttpPort = 8080;

    public const string ProductService = "product-service";
    public const string ProductDetailsService = "product-details-service";
    public const string InventoryService = "inventory-service";
    public const string CartService = "cart-service";
    public const string OrderService = "order-service";
    public const string ApiGateway = "api-gateway";
    public const string NotificationService = "notification-service";
    public const string RabbitMq = "rabbitmq";

    public static string BaseUrl(string composeServiceName) =>
        $"http://{composeServiceName}:{HttpPort}";
}