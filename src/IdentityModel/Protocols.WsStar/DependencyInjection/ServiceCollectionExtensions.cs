using System;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Solid.IdentityModel.Protocols;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWsSerializer(this IServiceCollection services, Action<WsSerializerBuilder> configure)
    {
        var builder = new WsSerializerBuilder(services);
        configure(builder);
        services.TryAddSingleton<WsSerializer>();
        return services;
    }
}