using System.Xml;

#pragma warning disable 1591

namespace Solid.IdentityModel.Protocols.WsSecurity
{
    public partial class WsSecuritySerializer :
        IProtocolSerializer<SecurityTokenReference>,
        IProtocolSerializer<SecurityHeader>,
        IProtocolSerializer<KeyIdentifier>
    {
        SecurityTokenReference IProtocolSerializer<SecurityTokenReference>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
            => ReadSecurityTokenReference(reader, serializer, CreateContext(reader));

        SecurityTokenReference IProtocolSerializer<SecurityTokenReference>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
            => ReadSecurityTokenReference(reader, serializer, context);

        bool IProtocolSerializer<SecurityTokenReference>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out SecurityTokenReference entity)
            => TryReadSecurityTokenReference(reader, serializer, CreateContext(reader), out entity);

        bool IProtocolSerializer<SecurityTokenReference>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out SecurityTokenReference entity)
            => TryReadSecurityTokenReference(reader, serializer, context, out entity);

        void IProtocolSerializer<SecurityTokenReference>.WriteEntity(XmlDictionaryWriter writer, SecurityTokenReference entity, WsSerializer serializer, WsSerializationContext context)
            => WriteSecurityTokenReference(writer, entity, serializer, context);

        SecurityHeader IProtocolSerializer<SecurityHeader>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
            => ReadSecurityHeader(reader, serializer, CreateContext(reader));

        SecurityHeader IProtocolSerializer<SecurityHeader>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
            => ReadSecurityHeader(reader, serializer, context);

        bool IProtocolSerializer<SecurityHeader>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out SecurityHeader entity)
            => TryReadSecurityHeader(reader, serializer, CreateContext(reader), out entity);

        bool IProtocolSerializer<SecurityHeader>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out SecurityHeader entity)
            => TryReadSecurityHeader(reader, serializer, context, out entity);

        void IProtocolSerializer<SecurityHeader>.WriteEntity(XmlDictionaryWriter writer, SecurityHeader entity, WsSerializer serializer, WsSerializationContext context)
            => WriteSecurityHeader(writer, entity, serializer, context);

        KeyIdentifier IProtocolSerializer<KeyIdentifier>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
            => ReadKeyIdentifier(reader, serializer, CreateContext(reader));

        KeyIdentifier IProtocolSerializer<KeyIdentifier>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
            => ReadKeyIdentifier(reader, serializer, context);

        bool IProtocolSerializer<KeyIdentifier>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out KeyIdentifier entity)
            => TryReadKeyIdentifier(reader, serializer, CreateContext(reader), out entity);

        bool IProtocolSerializer<KeyIdentifier>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out KeyIdentifier entity)
            => TryReadKeyIdentifier(reader, serializer, context, out entity);

        void IProtocolSerializer<KeyIdentifier>.WriteEntity(XmlDictionaryWriter writer, KeyIdentifier entity, WsSerializer serializer, WsSerializationContext context)
            => WriteKeyIdentifier(writer, entity, serializer, context);
    }
}
