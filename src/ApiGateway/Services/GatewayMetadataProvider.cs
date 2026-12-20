using ApiGateway.Interfaces;

namespace ApiGateway.Services;

public sealed class GatewayMetadataProvider : IGatewayMetadataProvider
{
    public string ServiceName => "ApiGateway";
}