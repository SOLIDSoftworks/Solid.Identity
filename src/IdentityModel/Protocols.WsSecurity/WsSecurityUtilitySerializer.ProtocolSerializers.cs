using System.Xml;

namespace Solid.IdentityModel.Protocols.WsSecurity;

public partial class WsSecurityUtilitySerializer : IProtocolSerializer<Timestamp>
{
    Timestamp IProtocolSerializer<Timestamp>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
        => ReadTimestamp(reader, serializer, CreateContext(reader));

    Timestamp IProtocolSerializer<Timestamp>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        => ReadTimestamp(reader, serializer, context);

    bool IProtocolSerializer<Timestamp>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out Timestamp entity)
        => TryReadTimestamp(reader, serializer, CreateContext(reader), out entity);

    bool IProtocolSerializer<Timestamp>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out Timestamp entity)
        => TryReadTimestamp(reader, serializer, context, out entity);

    void IProtocolSerializer<Timestamp>.WriteEntity(XmlDictionaryWriter writer, Timestamp entity, WsSerializer serializer, WsSerializationContext context)
        => WriteTimestamp(writer, entity, serializer, context);
}
