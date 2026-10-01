using System.Xml;

#pragma warning disable 1591

namespace Solid.IdentityModel.Protocols.WsAddressing
{
    public partial class WsAddressingSerializer : IProtocolSerializer<EndpointReference>
    {
        EndpointReference IProtocolSerializer<EndpointReference>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
            => ReadEndpointReference(reader, serializer, CreateContext(reader));

        EndpointReference IProtocolSerializer<EndpointReference>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
            => ReadEndpointReference(reader, serializer, context);

        bool IProtocolSerializer<EndpointReference>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out EndpointReference entity)
            => TryReadEndpointReference(reader, serializer, CreateContext(reader), out entity);

        bool IProtocolSerializer<EndpointReference>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out EndpointReference entity)
            => TryReadEndpointReference(reader, serializer, context, out entity);

        void IProtocolSerializer<EndpointReference>.WriteEntity(XmlDictionaryWriter writer, EndpointReference entity, WsSerializer serializer, WsSerializationContext context)
            => WriteEndpointReference(writer, entity, serializer, context);
    }
}
