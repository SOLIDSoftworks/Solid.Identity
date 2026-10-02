using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Solid.IdentityModel.Protocols;

public class WsSerializerBuilder
{
    public IServiceCollection Services { get; }

    internal WsSerializerBuilder(IServiceCollection services)
    {
        Services = services;
    }
    
    public WsSerializerBuilder TryAddProtocolSerializer<TSerializer>()
        where TSerializer : ProtocolSerializer
    {
        Services.TryAddSingleton<TSerializer>();
        Services.TryAddEnumerable(ServiceDescriptor.Singleton<ProtocolSerializer, TSerializer>());
        return this;
    }
    
    public WsSerializerBuilder TryAddProtocolSerializer<TSerializer, TImplementation>()
        where TSerializer : ProtocolSerializer
        where TImplementation : TSerializer
    {
        Services.TryAddSingleton<TSerializer, TImplementation>();
        Services.TryAddEnumerable(ServiceDescriptor.Singleton<ProtocolSerializer, TSerializer>());
        return this;
    }
}