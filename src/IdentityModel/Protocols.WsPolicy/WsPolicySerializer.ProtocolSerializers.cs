using System.Xml;

#pragma warning disable 1591

namespace Solid.IdentityModel.Protocols.WsPolicy
{
    public partial class WsPolicySerializer : IProtocolSerializer<AppliesTo>, IProtocolSerializer<PolicyReference>
    {
        AppliesTo IProtocolSerializer<AppliesTo>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
            => ReadAppliesTo(reader, serializer, CreateContext(reader));

        AppliesTo IProtocolSerializer<AppliesTo>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
            => ReadAppliesTo(reader, serializer, context);

        bool IProtocolSerializer<AppliesTo>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out AppliesTo entity)
            => TryReadAppliesTo(reader, serializer, CreateContext(reader), out entity);

        bool IProtocolSerializer<AppliesTo>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out AppliesTo entity)
            => TryReadAppliesTo(reader, serializer, context, out entity);

        void IProtocolSerializer<AppliesTo>.WriteEntity(XmlDictionaryWriter writer, AppliesTo entity, WsSerializer serializer, WsSerializationContext context)
            => WriteAppliesTo(writer, entity, serializer, context);

        PolicyReference IProtocolSerializer<PolicyReference>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer)
            => ReadPolicyReference(reader, serializer, CreateContext(reader));

        PolicyReference IProtocolSerializer<PolicyReference>.ReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
            => ReadPolicyReference(reader, serializer, context);

        bool IProtocolSerializer<PolicyReference>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, out PolicyReference entity)
            => TryReadPolicyReference(reader, serializer, CreateContext(reader), out entity);

        bool IProtocolSerializer<PolicyReference>.TryReadEntity(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out PolicyReference entity)
            => TryReadPolicyReference(reader, serializer, context, out entity);

        void IProtocolSerializer<PolicyReference>.WriteEntity(XmlDictionaryWriter writer, PolicyReference entity, WsSerializer serializer, WsSerializationContext context)
            => WritePolicyReference(writer, entity, serializer, context);
    }
}
