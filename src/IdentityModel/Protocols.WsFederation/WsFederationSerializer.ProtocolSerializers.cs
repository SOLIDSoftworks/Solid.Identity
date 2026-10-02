using System.Xml;

#pragma warning disable 1591

namespace Solid.IdentityModel.Protocols.WsFed
{
    public partial class WsFederationSerializer :
        IProtocolSerializer<AdditionalContext>,
        IProtocolSerializer<ContextItem>,
        IProtocolSerializer<ClaimType>
    {
        AdditionalContext IProtocolSerializer<AdditionalContext>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
            => ReadAdditionalContext(reader, serializer, CreateContext(reader));

        AdditionalContext IProtocolSerializer<AdditionalContext>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
            => ReadAdditionalContext(reader, serializer, context);

        bool IProtocolSerializer<AdditionalContext>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out AdditionalContext entity)
            => TryReadAdditionalContext(reader, serializer, CreateContext(reader), out entity);

        bool IProtocolSerializer<AdditionalContext>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out AdditionalContext entity)
            => TryReadAdditionalContext(reader, serializer, context, out entity);

        void IProtocolSerializer<AdditionalContext>.WriteEntity(XmlDictionaryWriter writer, AdditionalContext entity, WsSerializer serializer, WsSerializationContext context)
            => WriteAdditionalContext(writer, entity, serializer, context);

        ContextItem IProtocolSerializer<ContextItem>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
            => ReadContextItem(reader, serializer, CreateContext(reader));

        ContextItem IProtocolSerializer<ContextItem>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
            => ReadContextItem(reader, serializer, context);

        bool IProtocolSerializer<ContextItem>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out ContextItem entity)
            => TryReadContextItem(reader, serializer, CreateContext(reader), out entity);

        bool IProtocolSerializer<ContextItem>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out ContextItem entity)
            => TryReadContextItem(reader, serializer, context, out entity);

        void IProtocolSerializer<ContextItem>.WriteEntity(XmlDictionaryWriter writer, ContextItem entity, WsSerializer serializer, WsSerializationContext context)
            => WriteContextItem(writer, entity, serializer, context);

        ClaimType IProtocolSerializer<ClaimType>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
            => ReadClaimType(reader, serializer, CreateContext(reader));

        ClaimType IProtocolSerializer<ClaimType>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
            => ReadClaimType(reader, serializer, context);

        bool IProtocolSerializer<ClaimType>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out ClaimType entity)
            => TryReadClaimType(reader, serializer, CreateContext(reader), out entity);

        bool IProtocolSerializer<ClaimType>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out ClaimType entity)
            => TryReadClaimType(reader, serializer, context, out entity);

        void IProtocolSerializer<ClaimType>.WriteEntity(XmlDictionaryWriter writer, ClaimType entity, WsSerializer serializer, WsSerializationContext context)
            => WriteClaimType(writer, entity, serializer, context);
    }
}
