using System;
using System.Xml;
using Microsoft.IdentityModel.Logging;
using Microsoft.IdentityModel.Xml;
using Solid.IdentityModel.Protocols.WsAddressing;
using Solid.IdentityModel.Protocols.WsSecurity;
using XmlException = System.Xml.XmlException;

#pragma warning disable 1591

namespace Solid.IdentityModel.Protocols.WsPolicy
{
    /// <summary>Reads and writes the supported WS-Policy elements.</summary>
    public partial class WsPolicySerializer : ProtocolSerializer
    {
        protected override string[] SupportedEntities => [WsSecurityPolicyElements.AppliesTo, WsSecurityPolicyElements.PolicyReference];

        protected override WsProtocolConstants GetProtocolConstants(WsSerializationContext context)
            => context.SecurityPolicy;

        protected override WsSerializationContext CreateContext(string ns)
        {
            if (!WsSecurityPolicyConstants.KnownNamespaces.TryGetValue(ns, out var policy))
                throw new XmlException("Cannot create WS-Policy serialization context for " + ns);

            return new WsSerializationContext { SecurityPolicy = policy };
        }

        // Legacy entry points used by WS-Trust until it is converted to aggregate dispatch.
        public virtual AppliesTo ReadAppliesTo(XmlDictionaryReader reader, string @namespace)
            => ReadAppliesTo(reader, new WsSerializer([this, new WsAddressingSerializer()]), CreateContext(@namespace));

        public virtual PolicyReference ReadPolicyReference(XmlDictionaryReader reader, string @namespace)
            => ReadPolicyReference(reader, new WsSerializer([this]), CreateContext(@namespace));

        public static void WriteAppliesTo(XmlDictionaryWriter writer, WsSerializationContext context, AppliesTo appliesTo)
            => new WsSerializer([new WsPolicySerializer(), new WsAddressingSerializer()]).WriteEntity(writer, appliesTo, context);

        public static void WritePolicyReference(XmlDictionaryWriter writer, WsSerializationContext context, PolicyReference policyReference)
            => new WsSerializer([new WsPolicySerializer()]).WriteEntity(writer, policyReference, context);

        private AppliesTo ReadAppliesTo(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        {
            AssertReader(reader, WsSecurityPolicyElements.AppliesTo, context);
            _ = TryReadAppliesTo(reader, serializer, context, out var entity);
            return entity;
        }

        protected virtual bool TryReadAppliesTo(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out AppliesTo entity)
        {
            if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
            if (context?.SecurityPolicy == null) throw LogHelper.LogArgumentNullException(nameof(context));
            if (reader.LocalName != WsSecurityPolicyElements.AppliesTo || reader.NamespaceURI != context.SecurityPolicy.Namespace)
                return Out.False(out entity);

            var result = CreateAppliesTo(context, XmlAttributeDescriptor.ReadAttributes(reader));
            ReadNode(reader, serializer, context, result, ReadAppliesToChildNode);
            entity = result;
            return true;
        }

        protected virtual AppliesTo CreateAppliesTo(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
            => new AppliesTo();

        protected virtual void ReadAppliesToChildNode(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, AppliesTo appliesTo)
        {
            // Legacy callers supply only the policy namespace. An addressing child can select
            // its own version; aggregate callers pass the complete context instead.
            if (context.Addressing == null &&
                reader.LocalName == WsAddressingElements.EndpointReference &&
                WsAddressingConstants.KnownNamespaces.ContainsKey(reader.NamespaceURI) &&
                serializer.TryReadEntity<EndpointReference>(reader, out var inferred))
                appliesTo.EndpointReference = inferred;
            else if (context.Addressing != null && serializer.TryReadEntity<EndpointReference>(reader, context, out var reference))
                appliesTo.EndpointReference = reference;
            else
                reader.Skip();
        }

        protected virtual void WriteAppliesTo(XmlDictionaryWriter writer, AppliesTo entity, WsSerializer serializer, WsSerializationContext context)
        {
            WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
            writer.WriteStartElement(context.SecurityPolicy.DefaultPrefix, WsSecurityPolicyElements.AppliesTo, context.SecurityPolicy.Namespace);
            if (entity.EndpointReference != null)
                serializer.WriteEntity(writer, entity.EndpointReference, context);
            writer.WriteEndElement();
        }

        private PolicyReference ReadPolicyReference(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context)
        {
            AssertReader(reader, WsSecurityPolicyElements.PolicyReference, context);
            _ = TryReadPolicyReference(reader, serializer, context, out var entity);
            return entity;
        }

        protected virtual bool TryReadPolicyReference(XmlDictionaryReader reader, WsSerializer serializer, WsSerializationContext context, out PolicyReference entity)
        {
            if (reader == null) throw LogHelper.LogArgumentNullException(nameof(reader));
            if (context?.SecurityPolicy == null) throw LogHelper.LogArgumentNullException(nameof(context));
            if (reader.LocalName != WsSecurityPolicyElements.PolicyReference || reader.NamespaceURI != context.SecurityPolicy.Namespace)
                return Out.False(out entity);

            var result = CreatePolicyReference(context, XmlAttributeDescriptor.ReadAttributes(reader));
            // PolicyReference has no modeled child elements.
            ReadNode(reader, serializer, context, result, (r, _, _, _) => r.Skip());
            entity = result;
            return true;
        }

        protected virtual PolicyReference CreatePolicyReference(WsSerializationContext context, XmlAttributeDescriptor[] attributes)
        {
            var reference = new PolicyReference();
            foreach (var attribute in attributes)
            {
                // WS-Policy defines these attributes as unqualified.
                if (attribute.NamespaceUri != string.Empty) continue;
                if (attribute.LocalName == WsSecurityPolicyAttributes.URI) reference.Uri = attribute.Value;
                else if (attribute.LocalName == WsSecurityPolicyAttributes.Digest) reference.Digest = attribute.Value;
                else if (attribute.LocalName == WsSecurityPolicyAttributes.DigestAlgorithm) reference.DigestAlgorithm = attribute.Value;
            }
            return reference;
        }

        protected virtual void WritePolicyReference(XmlDictionaryWriter writer, PolicyReference entity, WsSerializer serializer, WsSerializationContext context)
        {
            WsUtils.ValidateParamsForWriting(writer, context, entity, nameof(entity));
            writer.WriteStartElement(context.SecurityPolicy.DefaultPrefix, WsSecurityPolicyElements.PolicyReference, context.SecurityPolicy.Namespace);
            if (!string.IsNullOrEmpty(entity.Uri)) writer.WriteAttributeString(WsSecurityPolicyAttributes.URI, entity.Uri);
            if (!string.IsNullOrEmpty(entity.Digest)) writer.WriteAttributeString(WsSecurityPolicyAttributes.Digest, entity.Digest);
            if (!string.IsNullOrEmpty(entity.DigestAlgorithm)) writer.WriteAttributeString(WsSecurityPolicyAttributes.DigestAlgorithm, entity.DigestAlgorithm);
            writer.WriteEndElement();
        }
    }
}
